// pch.cpp: 与预编译标头对应的源文件

#include "framework.h"
#include "pch.h"
#include <pcl/io/ply_io.h>
#include <queue>
#include <boost/thread/mutex.hpp>
#include <boost/thread/condition_variable.hpp>
#include <boost/thread/lock_guard.hpp>
#include <boost/thread/locks.hpp>
#include <boost/thread/thread.hpp>
#include <boost/atomic.hpp>

using namespace std;
using namespace cv;
using namespace pcl;

using pcl_ptr = pcl::PointCloud<pcl::PointXYZ>::Ptr;

AS_CAM_PTR newdev = nullptr;
static AppState g_appState = AppState_Uninit;
static int32_t g_autoReconnect = 1;

// 相机内参（仅用于坐标转换）
static float fxir = 0.00f, fyir = 0.00f, cxir = 0.00f, cyir = 0.00f;
static float fxrgb = 0.00f, fyrgb = 0.00f, cxrgb = 0.00f, cyrgb = 0.00f;
std::list<AS_CAM_PTR> devList;

static boost::atomic<bool> callBackGround(false);
static boost::atomic<bool> getVol(false);
static bool initBack = true;
static bool getFirstPoints = true;
static bool getBackZoom = false;
static float heightTemp = 0.0f;
static float heightTempFirst = 0.0f;
static bool heightTempFirstFlag = true;

// 简化：仅保留实际使用的字段
struct ContainerInfo
{
	float length, width, height;
	int32_t centerRGBX, centerRGBY, centerDepthX, centerDepthY;
	bool highFlag;
	float volume, timeout;
	int32_t highCheckPoints;
};
static_assert(sizeof(ContainerInfo) == 44, "ContainerInfo must be 44 bytes");

struct Setting
{
	float backDistanceThreshold;
	int backMaxIterations;
	float heightFilter;
	int heightAlarmCount;
	int volSize;
	float outlierRemovalRadiusSearch;
	int outlierRemovalMinNeighborsInRadius;
	float checkROILength, checkROIWidth;
	float filterHeightUpper, filterHeightDown;
	float cantainrLength, cantainrWidth, cantainrHeight;
	int alignedAndOrdered;
	float fixLength, fixWidth;
};

struct RearInfo
{
	int top, left, width, height;
};
// 运行参数（与 Setting 同步，Init/WriteProperty 写入）
static float backDistanceThreshold = 5.f;
static int backMaxIterations = 1000;
static float heightFilter = 10.f;
static int heightAlarmCount = 100;
static int volSize = 2;
static float outlierRemovalRadiusSearch = 15.f;
static int outlierRemovalMinNeighborsInRadius = 30;
static float checkROILength = 0.8f, checkROIWidth = 0.8f;
static float filterHeightUpper = 30.f, filterHeightDown = 30.f;
static float cantainrHeight = 300.f, cantainrLength = 595.f, cantainrWidth = 390.f;
static float fixLength = 0.f, fixWidth = 0.f;
static int alignedAndOrdered = 0;

static bool showBack = true, showSafe = true;
static bool getcolor = false, getdepth = false, getpm = false;
static cv::Point backLeftUp(100, 100), safeLeftUp(100, 100);
static int backImageWidth = 100, backImageHeight = 100, safeImageWidth = 100, safeImageHeight = 100;

static std::vector<cv::Point> g_depthBoxPoints;
static boost::mutex g_depthBoxPointsMutex;
static std::vector<cv::Point> g_rgbHighPoints;
static boost::mutex g_rgbHighPointsMutex;

// safeLeftUp 对应的点云 3D 边界（取背景时从四角点云更新），体积测量时用于判断是否超出 ROI
static float g_safeROI_minX = 0.f, g_safeROI_maxX = 0.f;
static float g_safeROI_minY = 0.f, g_safeROI_maxY = 0.f;
static float g_safeROI_minZ = 0.f, g_safeROI_maxZ = 0.f;
static bool g_safeROI_valid = false;

Eigen::Affine3f transform_beginX = Eigen::Affine3f::Identity();
Eigen::Affine3f transform_beginY = Eigen::Affine3f::Identity();
Eigen::Affine3f transform_endX = Eigen::Affine3f::Identity();
Eigen::Affine3f transform_endY = Eigen::Affine3f::Identity();

static App_Cb callbackdepth;
static App_Cb callbackcolor;
static AppEvent_Cb g_eventCallback;
static AppPm_Cb callbackpm;

/** 向已注册的调用方发送事件；未注册事件回调时安全忽略。 */
static inline void EmitEvent(int32_t id, const char* msg)
{
	if (g_eventCallback)
	{
		g_eventCallback(id, msg);
	}
}

// safe ROI 校验块必须保持原文不变，因此将其中的旧调用语法映射到空指针安全的事件入口。
#define callbackevent(...) EmitEvent(__VA_ARGS__)

static AS_CAM_Parameter_s m_cam_parameter;

//---------- 异步工作队列：耗时计算不阻塞采集回调 ----------
enum CloudTaskMode { TaskMode_None = 0, TaskMode_BackGround = 1, TaskMode_GetVol = 2, TaskMode_Exit = -1 };
struct CloudTask
{
	CloudTaskMode mode;
	std::vector<float> pointData;
	int width, height;
};
static std::queue<CloudTask> g_taskQueue;
static boost::mutex g_queueMutex;
static boost::condition_variable g_queueCond;
static boost::atomic<bool> g_workerRunning(true);
static boost::thread g_workerThread;

static void WorkerThreadFunc();
static void StartWorkerIfNeeded();
static void StopWorker();
bool ConvertToPCLCloudBackGround(const float* raw_data, int width, int height, pcl::PointCloud<pcl::PointXYZ>::Ptr output_cloud);

// 更明确的变量命名
std::tuple<double, double, double> rotatePoint(double x, double y, double z)
{
	return {
		m_cam_parameter.R00 * x + m_cam_parameter.R01 * y + m_cam_parameter.R02 * z,
		m_cam_parameter.R10 * x + m_cam_parameter.R11 * y + m_cam_parameter.R12 * z,
		m_cam_parameter.R20 * x + m_cam_parameter.R21 * y + m_cam_parameter.R22 * z
	};
}

Point convertCloudToRGB(double x, double y, double z)
{
	// 显式解包元组
	auto rotated = rotatePoint(x, y, z);
	double X_rot = std::get<0>(rotated);
	double Y_rot = std::get<1>(rotated);
	double Z_rot = std::get<2>(rotated);

	// 应用平移
	double X = X_rot + m_cam_parameter.T1;
	double Y = Y_rot + m_cam_parameter.T2;
	double Z = Z_rot + m_cam_parameter.T3;

	if (Z <= 1e-6) return { -1, -1 }; // 添加微小容差

	// ... 保持后续计算不变 ...
	double x_normalized = X / Z;
	double y_normalized = Y / Z;

	// 畸变计算（保持相同）
	double r2 = x_normalized * x_normalized + y_normalized * y_normalized;
	double radial = 1 + m_cam_parameter.K1rgb * r2 + m_cam_parameter.K2rgb * r2 * r2 + m_cam_parameter.K3rgb * r2 * r2 * r2;

	double tangential_x = 2 * m_cam_parameter.P1rgb * x_normalized * y_normalized + m_cam_parameter.P2rgb * (r2 + 2 * x_normalized * x_normalized);
	double tangential_y = m_cam_parameter.P1rgb * (r2 + 2 * y_normalized * y_normalized) + 2 * m_cam_parameter.P2rgb * x_normalized * y_normalized;

	double x_distorted = x_normalized * radial + tangential_x;
	double y_distorted = y_normalized * radial + tangential_y;

	int u = static_cast<int>(std::round(m_cam_parameter.fxrgb * x_distorted + m_cam_parameter.cxrgb));
	int v = static_cast<int>(std::round(m_cam_parameter.fyrgb * y_distorted + m_cam_parameter.cyrgb));
	Point point;
	point.x = u;
	point.y = v;

	return point;
}
Point convertCloudToDepth(double x, double y, double z)
{
	// 点云已经位于 Depth/IR 坐标系，直接使用 IR 内参投影，不能重复应用 RGB 外参。
	if (z <= 1e-6) return { -1, -1 };

	double x_normalized = x / z;
	double y_normalized = y / z;

	// 畸变计算（保持相同）
	double r2 = x_normalized * x_normalized + y_normalized * y_normalized;
	double radial = 1 + m_cam_parameter.K1ir * r2 + m_cam_parameter.K2ir * r2 * r2 + m_cam_parameter.K3ir * r2 * r2 * r2;

	double tangential_x = 2 * m_cam_parameter.P1ir * x_normalized * y_normalized + m_cam_parameter.P2ir * (r2 + 2 * x_normalized * x_normalized);
	double tangential_y = m_cam_parameter.P1ir * (r2 + 2 * y_normalized * y_normalized) + 2 * m_cam_parameter.P2ir * x_normalized * y_normalized;

	double x_distorted = x_normalized * radial + tangential_x;
	double y_distorted = y_normalized * radial + tangential_y;

	int u = static_cast<int>(std::round(m_cam_parameter.fxir * x_distorted + m_cam_parameter.cxir));
	int v = static_cast<int>(std::round(m_cam_parameter.fyir * y_distorted + m_cam_parameter.cyir));
	Point point;
	point.x = u;
	point.y = v;

	return point;
}
void onDetached(AS_CAM_ATTR_S *attr, void *privateData)
{
	if (newdev == nullptr) return;
	int ret = 0;
	AS_CAM_ATTR_S t_attr;
	ret = AS_SDK_GetCameraAttrs(newdev, t_attr);
	if (ret < 0) {
		EmitEvent(-1, "CAMERA_ERROR");
		return;
	}
	ret = AS_SDK_StopStream(newdev, 0);
	if (ret != 0) { }
	ret = AS_SDK_CloseCamera(newdev);
	if (ret != 0) { }
	ret = AS_SDK_DestoryCamHandle(newdev);
	if (ret == 0) newdev = nullptr;
	g_appState = (g_autoReconnect ? AppState_Listening : AppState_Inited);
	EmitEvent(-1, "CAMERA_DETACHED");
}


// 转换原始数据到 pcl::PointCloud
bool ConvertToPCLCloud(const float* raw_data, size_t point_count,pcl::PointCloud<pcl::PointXYZ>& output_cloud) {
	if (point_count == 0 || raw_data == nullptr) {
		return false;
	}

	output_cloud.clear();
	output_cloud.reserve(point_count);

	for (size_t i = 0; i < point_count; ++i) {
		const float* point_ptr = raw_data + i * 3;
		pcl::PointXYZ p;
		p.x = point_ptr[0];  // 毫米转米
		p.y = point_ptr[1];
		p.z = point_ptr[2];
		output_cloud.push_back(p);
	}
	return true;
}
bool isPointInRotatedRect(const cv::Point2f &point, const cv::RotatedRect &rotatedRect)
{
	cv::Point2f vertices[4];
	rotatedRect.points(vertices);  // 获取旋转矩形的四个顶点

	// 将四个顶点放入一个向量中
	std::vector<cv::Point2f> contour(vertices, vertices + 4);

	// 使用pointPolygonTest判断点是否在多边形内
	double isInside = cv::pointPolygonTest(contour, point, false);
	return isInside >= 0;
}
static float scaleX = 1.0f;
static float scaleY = 1.0f;
static float scaleXTemp = 1.0f;
static float scaleYTemp = 1.0f;
static float point[3];
static Point2f vertices[4];

// 在 worker 线程中调用；绘制点分别加锁发布。成功返回 ContainerInfo* 由调用方 callbackpm 后 delete，失败返回 nullptr
static ContainerInfo* CalBackPoints(const float* raw_data, size_t point_count, int widthImage, int heightImage, pcl::PointCloud<pcl::PointXYZ>& output_cloud) {
	if (point_count == 0 || raw_data == nullptr || widthImage <= 0 || heightImage <= 0) return nullptr;
	const size_t imagePointCount = static_cast<size_t>(widthImage) * static_cast<size_t>(heightImage);
	if (point_count < imagePointCount) return nullptr;

	clock_t start = clock();
	output_cloud.clear();
	{
		boost::lock_guard<boost::mutex> lock(g_depthBoxPointsMutex);
		g_depthBoxPoints.clear();
	}
	{
		boost::lock_guard<boost::mutex> lock(g_rgbHighPointsMutex);
		g_rgbHighPoints.clear();
	}
	const int safeStartX = std::max(0, std::min(widthImage, safeLeftUp.x));
	const int safeStartY = std::max(0, std::min(heightImage, safeLeftUp.y));
	const int safeEndX = static_cast<int>(std::max<int64_t>(0, std::min<int64_t>(
		widthImage, static_cast<int64_t>(safeLeftUp.x) + std::max(0, safeImageWidth))));
	const int safeEndY = static_cast<int>(std::max<int64_t>(0, std::min<int64_t>(
		heightImage, static_cast<int64_t>(safeLeftUp.y) + std::max(0, safeImageHeight))));
	//output_cloud.reserve(point_count);
	for (int i = 0; i < heightImage; i++)
	{
		for (int j = 0; j < widthImage; j++) {
			if (i >= safeStartY && i < safeEndY && j >= safeStartX && j < safeEndX) {

				const float* point_ptr = raw_data + (i*widthImage + j) * 3;
				pcl::PointXYZ p;
				p.x = point_ptr[0];  // 毫米转米
				p.y = point_ptr[1];
				p.z = point_ptr[2];
				output_cloud.push_back(p);
			}
		}
	}

	pcl::PointCloud<pcl::PointXYZ>::Ptr transformed_cloud(new pcl::PointCloud<pcl::PointXYZ>());
	pcl::PointCloud<pcl::PointXYZ>::Ptr transformed_cloud_2(new pcl::PointCloud<pcl::PointXYZ>());
	pcl::PointCloud<pcl::PointXYZ>::Ptr transformed_cloud_20(new pcl::PointCloud<pcl::PointXYZ>());
	pcl::PointCloud<pcl::PointXYZ>::Ptr cloud_filtered(new pcl::PointCloud<pcl::PointXYZ>());
	pcl::PointCloud<pcl::PointXYZ>::Ptr cloud_filteredinside(new pcl::PointCloud<pcl::PointXYZ>());
	pcl::PointCloud<pcl::PointXYZ>::Ptr cloud_filteredupper(new pcl::PointCloud<pcl::PointXYZ>());

	pcl::transformPointCloud(output_cloud, *transformed_cloud, transform_beginX);
	if(heightTempFirstFlag)
		pcl::transformPointCloud(*transformed_cloud, *transformed_cloud_20, transform_beginY);
	else
		pcl::transformPointCloud(*transformed_cloud, *transformed_cloud_20, transform_endY);

	const float leaf_size = volSize > 0 ? static_cast<float>(volSize) : 1.0f;
	std::map<std::pair<int, int>, PointXYZ> grid_map;
	// 遍历所有点，找到每个栅格的最高点
	for (const auto& point : *transformed_cloud_20) {
		// 计算点所在的栅格索引
		int ix = static_cast<int>(point.x / leaf_size);
		int iy = static_cast<int>(point.y / leaf_size);

		// 检查该栅格是否已有点，或者当前点是否更高
		auto key = std::make_pair(ix, iy);
		if (grid_map.find(key) == grid_map.end() || point.z > grid_map[key].z) {
			grid_map[key] = point;
		}
	}

	// 创建结果点云
	pcl::PointCloud<pcl::PointXYZ>::Ptr  top_view_cloud(new pcl::PointCloud<pcl::PointXYZ>());
	top_view_cloud->reserve(grid_map.size());
	for (const auto& pair : grid_map) {
		top_view_cloud->push_back(pair.second);
	}
	top_view_cloud->width = static_cast<uint32_t>(top_view_cloud->size());
	top_view_cloud->height = 1;
	top_view_cloud->is_dense = true;
	// VoxelGrid滤波器
	pcl::VoxelGrid<pcl::PointXYZ> vg;
	vg.setInputCloud(top_view_cloud);
	vg.setLeafSize(leaf_size, leaf_size, leaf_size);
	vg.filter(*transformed_cloud_2);

	// 创建PassThrough过滤器对象
	pcl::PassThrough<pcl::PointXYZ> pass;
	pass.setInputCloud(transformed_cloud_2);
	pass.setFilterFieldName("z");  // 设置过滤轴为Z轴
	pass.setFilterLimits(heightTemp - cantainrHeight - filterHeightUpper, heightTemp - cantainrHeight + filterHeightDown);  // 设置Z轴上的范围，例如从0到1米
	// pass.setFilterLimitsNegative (true);  // 如果想要获取范围外的点云，设为true
	pass.filter(*cloud_filtered);

	if (cloud_filtered->points.size() > 1000) {
		pass.setFilterLimits(heightTemp - cantainrHeight - filterHeightUpper, heightTemp);  // 设置Z轴上的范围，例如从0到1米
		pass.filter(*cloud_filteredinside);

		pass.setFilterLimits(0, heightTemp - cantainrHeight - heightFilter);  // 设置Z轴上的范围，例如从0到1米
		pass.filter(*cloud_filteredupper);

		pcl::PointCloud<pcl::PointXYZ>::Ptr cloud_out_filtered(new pcl::PointCloud<pcl::PointXYZ>);

		// 创建滤波器对象
		pcl::RadiusOutlierRemoval<pcl::PointXYZ> outrem;
		// 设置输入点云
		outrem.setInputCloud(cloud_filtered);
		// 设置半径，单位是米
		outrem.setRadiusSearch(outlierRemovalRadiusSearch);
		// 设置半径内最小的邻近点数
		outrem.setMinNeighborsInRadius(outlierRemovalMinNeighborsInRadius);
		// 应用滤波器
		outrem.filter(*cloud_out_filtered);

		pcl::PointXYZ minPt, maxPt;

		for (size_t i = 0; i < cloud_out_filtered->points.size(); ++i) {
			const float* point_ptr = raw_data + i * 3;
		}

		vector<Point2f> hullContour;
		RotatedRect minRect;
		for (int j = 0; j < cloud_out_filtered->points.size(); ++j) {
			hullContour.push_back(Point2f(cloud_out_filtered->points[j].x, cloud_out_filtered->points[j].y));
		}
		double height = 0.00;
		double heightT = 0.00;
		int heightCount = 0;
		int heightAddCount = 0;
		float realWidth = 0.00;
		float realHeight = 0.00;
		pcl::PointCloud<pcl::PointXYZ>::Ptr cloud_out_filteredfilter(new pcl::PointCloud<pcl::PointXYZ>);
		if (hullContour.size() > 0) {
			// 测量前检查点云是否在 safe ROI 点云边界内，超出则返回异常
			if (g_safeROI_valid) {
				float mminX = 1e30f, mmaxX = -1e30f, mminY = 1e30f, mmaxY = -1e30f, mminZ = 1e30f, mmaxZ = -1e30f;
				for (const auto& pt : cloud_out_filtered->points) {
					mminX = std::min(mminX, pt.x); mmaxX = std::max(mmaxX, pt.x);
					mminY = std::min(mminY, pt.y); mmaxY = std::max(mmaxY, pt.y);
					mminZ = std::min(mminZ, pt.z); mmaxZ = std::max(mmaxZ, pt.z);
				}
				if (mminX < g_safeROI_minX || mmaxX > g_safeROI_maxX ||
					mminY < g_safeROI_minY || mmaxY > g_safeROI_maxY ||
					mminZ < g_safeROI_minZ || mmaxZ > g_safeROI_maxZ) {
					callbackevent(401, "EXCEED_MEASURE_ROI");
					return nullptr;
				}
			}
			minRect = minAreaRect(hullContour);
			realWidth = minRect.size.width;
			realHeight = minRect.size.height;
			if (getBackZoom) {
				getBackZoom = false;
				if (minRect.size.width > minRect.size.height)
				{
					scaleXTemp = cantainrLength / minRect.size.width;
					scaleYTemp = cantainrWidth / minRect.size.height;

					fixLength = minRect.size.width - cantainrLength;
					fixWidth = minRect.size.height - cantainrWidth;

				}
				else
				{
					scaleXTemp = cantainrLength / minRect.size.height;
					scaleYTemp = cantainrWidth / minRect.size.width;

					fixLength = minRect.size.height - cantainrLength;
					fixWidth = minRect.size.width - cantainrWidth;

				}
				char buffer[20];
				snprintf(buffer, sizeof(buffer), "%.2f,%.2f", fixLength, fixWidth); // 安全截断格式输出
				const char* volume_str = buffer;
				EmitEvent(5000, volume_str);
			}
			if (minRect.size.width > minRect.size.height)
			{
				scaleX =  checkROILength * scaleXTemp;
				scaleY =  checkROIWidth * scaleYTemp;
			}
			else
			{
				scaleX = checkROIWidth* scaleYTemp;
				scaleY = checkROILength* scaleXTemp;
			}			

			cv::Size2f newSize(minRect.size.width * scaleX, minRect.size.height * scaleY);
			cv::RotatedRect newRotatedRect(minRect.center, newSize, minRect.angle);

			for (int j = 0; j < cloud_filteredinside->points.size(); ++j) {
				bool inside = isPointInRotatedRect(Point2f(cloud_filteredinside->points[j].x, cloud_filteredinside->points[j].y), newRotatedRect);
				if (inside) {
					cloud_out_filteredfilter->push_back(cloud_filteredinside->points[j]);
					if ((heightTemp - cloud_filteredinside->points[j].z) > heightFilter) {
						heightAddCount++;
						float heightTT = (heightTemp - cloud_filteredinside->points[j].z);
						if (heightTT >= cantainrHeight)
							heightT += cantainrHeight;
						else
							heightT += heightTT;
					}
				}
			}
			ContainerInfo* containerInfo = new ContainerInfo();
			if (realWidth > realHeight) {
				containerInfo->length = realWidth - fixLength;
				containerInfo->width = realHeight - fixWidth;
			}
			else {
				containerInfo->length = realWidth - fixWidth;
				containerInfo->width = realHeight - fixLength;
			}
			double denom = static_cast<double>(cantainrHeight)
				* (static_cast<double>(cantainrLength) * checkROILength / leaf_size)
				* (static_cast<double>(cantainrWidth) * checkROIWidth / leaf_size);
			float vol = 0.0f;
			if (denom > 1e-6)
			{
				vol = static_cast<float>(heightT / denom * 100.0);
				vol = std::max(0.0f, std::min(vol, 100.0f));
			}
			containerInfo->volume = vol;
			containerInfo->height = cantainrHeight;
			containerInfo->centerDepthX = cxir;
			containerInfo->centerDepthY = cyir;
			containerInfo->centerRGBX = cxrgb;
			containerInfo->centerRGBY = cyrgb;
			containerInfo->highCheckPoints = heightAddCount;
			containerInfo->highFlag = (cloud_filteredupper->points.size() > heightAlarmCount);

			pcl::PointCloud<pcl::PointXYZ>::Ptr transformed_cloud_XBTOP(new pcl::PointCloud<pcl::PointXYZ>());
			transformed_cloud_XBTOP->width = 1;
			transformed_cloud_XBTOP->height = 8;
			transformed_cloud_XBTOP->resize(transformed_cloud_XBTOP->width*transformed_cloud_XBTOP->height);

			newRotatedRect.points(vertices);   //计算矩形的4个顶点
			transformed_cloud_XBTOP->points[0].x = vertices[0].x;
			transformed_cloud_XBTOP->points[0].y = vertices[0].y;
			transformed_cloud_XBTOP->points[0].z = heightTemp;

			transformed_cloud_XBTOP->points[1].x = vertices[1].x;
			transformed_cloud_XBTOP->points[1].y = vertices[1].y;
			transformed_cloud_XBTOP->points[1].z = heightTemp;


			transformed_cloud_XBTOP->points[2].x = vertices[2].x;
			transformed_cloud_XBTOP->points[2].y = vertices[2].y;
			transformed_cloud_XBTOP->points[2].z = heightTemp;


			transformed_cloud_XBTOP->points[3].x = vertices[3].x;
			transformed_cloud_XBTOP->points[3].y = vertices[3].y;
			transformed_cloud_XBTOP->points[3].z = heightTemp;
				

			transformed_cloud_XBTOP->points[4].x = vertices[0].x;
			transformed_cloud_XBTOP->points[4].y = vertices[0].y;
			transformed_cloud_XBTOP->points[4].z = heightTemp - cantainrHeight;

			transformed_cloud_XBTOP->points[5].x = vertices[1].x;
			transformed_cloud_XBTOP->points[5].y = vertices[1].y;
			transformed_cloud_XBTOP->points[5].z = heightTemp - cantainrHeight;


			transformed_cloud_XBTOP->points[6].x = vertices[2].x;
			transformed_cloud_XBTOP->points[6].y = vertices[2].y;
			transformed_cloud_XBTOP->points[6].z = heightTemp - cantainrHeight;


			transformed_cloud_XBTOP->points[7].x = vertices[3].x;
			transformed_cloud_XBTOP->points[7].y = vertices[3].y;
			transformed_cloud_XBTOP->points[7].z = heightTemp - cantainrHeight;

			pcl::PointCloud<pcl::PointXYZ>::Ptr transformed_cloud_XETOP(new pcl::PointCloud<pcl::PointXYZ>());
			pcl::PointCloud<pcl::PointXYZ>::Ptr transformed_cloud_YETOP(new pcl::PointCloud<pcl::PointXYZ>());

			if (heightTempFirstFlag) {
				pcl::transformPointCloud(*transformed_cloud_XBTOP, *transformed_cloud_YETOP, transform_endY);
			}
			else {
				pcl::transformPointCloud(*transformed_cloud_XBTOP, *transformed_cloud_YETOP, transform_beginY);
			}

			pcl::transformPointCloud(*transformed_cloud_YETOP, *transformed_cloud_XETOP, transform_endX);

			{
				vector<Point> vertextempup;
				for (size_t m = 0; m < transformed_cloud_XETOP->points.size(); m++) {
					point[0] = transformed_cloud_XETOP->points[m].x;
					point[1] = transformed_cloud_XETOP->points[m].y;
					point[2] = transformed_cloud_XETOP->points[m].z;
					vertextempup.push_back(convertCloudToDepth(point[0], point[1], point[2]));
				}
				{
					boost::lock_guard<boost::mutex> lock(g_depthBoxPointsMutex);
					g_depthBoxPoints = std::move(vertextempup);
				}
			}

			pcl::PointCloud<pcl::PointXYZ>::Ptr transformed_cloud_XB(new pcl::PointCloud<pcl::PointXYZ>());

			for (int j = 0; j < cloud_filteredupper->points.size(); ++j) {
				transformed_cloud_XB->push_back(cloud_filteredupper->points[j]);
			}
			pcl::PointCloud<pcl::PointXYZ>::Ptr transformed_cloud_XE(new pcl::PointCloud<pcl::PointXYZ>());
			pcl::PointCloud<pcl::PointXYZ>::Ptr transformed_cloud_YE(new pcl::PointCloud<pcl::PointXYZ>());

			if (heightTempFirstFlag) {
				pcl::transformPointCloud(*transformed_cloud_XB, *transformed_cloud_YE, transform_endY);
			}
			else {
				pcl::transformPointCloud(*transformed_cloud_XB, *transformed_cloud_YE, transform_beginY);
			}

			pcl::transformPointCloud(*transformed_cloud_YE, *transformed_cloud_XE, transform_endX);

			{
				vector<Point> vertextempup;
				for (size_t m = 0; m < transformed_cloud_XE->points.size(); m++) {
					point[0] = transformed_cloud_XE->points[m].x;
					point[1] = transformed_cloud_XE->points[m].y;
					point[2] = transformed_cloud_XE->points[m].z;
					vertextempup.push_back(convertCloudToRGB(point[0], point[1], point[2]));
				}
				{
					boost::lock_guard<boost::mutex> lock(g_rgbHighPointsMutex);
					g_rgbHighPoints = std::move(vertextempup);
				}
			}
			containerInfo->timeout = (double)(clock() - start);
			return containerInfo;
		} else {
			EmitEvent(400, "CANTAINER_EMPTY");
		}
	} else {
		EmitEvent(400, "NO_CANTAINER");
	}
	return nullptr;
}

#undef callbackevent

#pragma managed(push, off)
static void WorkerThreadFunc()
{
	while (g_workerRunning) {
		CloudTask t;
		{
			boost::unique_lock<boost::mutex> lock(g_queueMutex);
			while (g_taskQueue.empty() && g_workerRunning) {
				g_queueCond.wait(lock);
			}
			if (!g_workerRunning) break;
			if (g_taskQueue.empty()) continue;
			t = std::move(g_taskQueue.front());
			g_taskQueue.pop();
		}
		if (t.mode == TaskMode_Exit) break;
		const float* raw = t.pointData.empty() ? nullptr : t.pointData.data();
		size_t point_count = t.pointData.size() / 3;
		pcl::PointCloud<pcl::PointXYZ>::Ptr cloud(new pcl::PointCloud<pcl::PointXYZ>);
		pcl::PointCloud<pcl::PointXYZ> cloudSource;
		if (t.mode == TaskMode_BackGround) {
			if (ConvertToPCLCloudBackGround(raw, t.width, t.height, cloud)) {
				getBackZoom = true;
				ContainerInfo* bgInfo = CalBackPoints(raw, point_count, t.width, t.height, cloudSource);
				if (bgInfo) delete bgInfo;
			}
			EmitEvent(0, "Ready");
		} else if (t.mode == TaskMode_GetVol) {
			ContainerInfo* info = CalBackPoints(raw, point_count, t.width, t.height, cloudSource);
			if (info) {
				EmitEvent(200, "MEASURE_SUCCESS");
				if (callbackpm)
				{
					callbackpm(info);
				}
				delete info;
			}
		}
	}
}
#pragma managed(pop)

static void StartWorkerIfNeeded()
{
	if (g_workerThread.joinable()) return;
	g_workerRunning = true;
	g_workerThread = boost::thread(WorkerThreadFunc);
}

static void StopWorker()
{
	g_workerRunning = false;
	{
		boost::lock_guard<boost::mutex> lock(g_queueMutex);
		std::queue<CloudTask> emptyQueue;
		g_taskQueue.swap(emptyQueue);
	}
	g_queueCond.notify_all();
	if (g_workerThread.joinable()) g_workerThread.join();
}

bool deleteFile(const std::string& path) {
	return (std::remove(path.c_str()) == 0);
}

// 根据 safeLeftUp 图像四角，从点云中取对应 3D 点并更新 safe ROI 点云边界
static void UpdateSafeROIPointCloudBounds(const float* raw_data, int width, int height) {
	int x0 = std::max(0, std::min(safeLeftUp.x, width - 1));
	int y0 = std::max(0, std::min(safeLeftUp.y, height - 1));
	int x1 = std::max(0, std::min(safeLeftUp.x + safeImageWidth, width - 1));
	int y1 = std::max(0, std::min(safeLeftUp.y + safeImageHeight, height - 1));
	float minX = 1e30f, maxX = -1e30f, minY = 1e30f, maxY = -1e30f, minZ = 1e30f, maxZ = -1e30f;
	auto add = [&](int j, int i) {
		int idx = (i * width + j) * 3;
		float x = raw_data[idx], y = raw_data[idx + 1], z = raw_data[idx + 2];
		if (z > 1e-6f && z < 1e6f) {
			minX = std::min(minX, x); maxX = std::max(maxX, x);
			minY = std::min(minY, y); maxY = std::max(maxY, y);
			minZ = std::min(minZ, z); maxZ = std::max(maxZ, z);
		}
	};
	add(x0, y0); add(x1, y0); add(x1, y1); add(x0, y1);
	if (minX <= maxX && minY <= maxY && minZ <= maxZ) {
		g_safeROI_minX = minX; g_safeROI_maxX = maxX;
		g_safeROI_minY = minY; g_safeROI_maxY = maxY;
		g_safeROI_minZ = minZ; g_safeROI_maxZ = maxZ;
		g_safeROI_valid = true;
	}
}

bool ConvertToPCLCloudBackGround(const float* raw_data, int width, int height, pcl::PointCloud<pcl::PointXYZ>::Ptr output_cloud) {
	if (raw_data == nullptr || width <= 0 || height <= 0 || output_cloud == nullptr) return false;
	heightTempFirstFlag = true;
	UpdateSafeROIPointCloudBounds(raw_data, width, height);
	if (!initBack) {
		deleteFile("background.ply");
	}
	pcl::PointCloud<pcl::PointXYZ>::Ptr pclbacktemp(new pcl::PointCloud<pcl::PointXYZ>);
	int nRet = pcl::io::loadPLYFile<pcl::PointXYZ>("background.ply", *pclbacktemp);
	const size_t expectedPointCount = static_cast<size_t>(width) * static_cast<size_t>(height);
	if (nRet == -1 || pclbacktemp->points.size() < expectedPointCount)
	{
		pclbacktemp->clear();
		pclbacktemp->reserve(expectedPointCount);
		for (int i = 0; i < height; i++)
		{
			for (int j = 0; j < width; j++) {
					const float* point_ptr = raw_data + (i*width + j) * 3;
					pcl::PointXYZ p;
					p.x = point_ptr[0];  // 毫米转米
					p.y = point_ptr[1];
					p.z = point_ptr[2];
					pclbacktemp->push_back(p);
			}
		}
		pcl::io::savePLYFile("background.ply", *pclbacktemp);
	}
	else
	{
		initBack = false;
	}
	const int backStartX = std::max(0, std::min(width, backLeftUp.x));
	const int backStartY = std::max(0, std::min(height, backLeftUp.y));
	const int backEndX = static_cast<int>(std::max<int64_t>(0, std::min<int64_t>(
		width, static_cast<int64_t>(backLeftUp.x) + std::max(0, backImageWidth))));
	const int backEndY = static_cast<int>(std::max<int64_t>(0, std::min<int64_t>(
		height, static_cast<int64_t>(backLeftUp.y) + std::max(0, backImageHeight))));
	for (int i = 0; i < height; i++)
	{
		for (int j = 0; j < width; j++) {
			if (i >= backStartY && i < backEndY && j >= backStartX && j < backEndX) {

				pcl::PointXYZ p;
				p.x = pclbacktemp->points[i*width + j].x;  // 毫米转米
				p.y = pclbacktemp->points[i*width + j].y;
				p.z = pclbacktemp->points[i*width + j].z;
				output_cloud->push_back(p);
			}
		}
	}
	pcl::SACSegmentation<pcl::PointXYZ> segPlane;
	pcl::ModelCoefficients::Ptr coefficientsPlaneFst(new pcl::ModelCoefficients);
	pcl::ModelCoefficients::Ptr coefficientsPlaneSed(new pcl::ModelCoefficients);
	segPlane.setOptimizeCoefficients(true);
	segPlane.setModelType(pcl::SACMODEL_PLANE);
	segPlane.setMethodType(pcl::SAC_RANSAC);    
	segPlane.setDistanceThreshold(backDistanceThreshold);
	segPlane.setMaxIterations(backMaxIterations);

	pcl::PointIndices::Ptr inliersPlane(new pcl::PointIndices());
	segPlane.setInputCloud(output_cloud);
	segPlane.segment(*inliersPlane, *coefficientsPlaneFst);
	if (inliersPlane->indices.size() == 0) {
		EmitEvent(400, "FAILED_TO_OBTAIN_THE_PLANE");
		return false;
	}
	if (coefficientsPlaneFst->values.size() < 4) {
		EmitEvent(400, "FAILED_TO_OBTAIN_THE_PLANE");
		return false;
	}
	float a = coefficientsPlaneFst->values[0];
	float b = coefficientsPlaneFst->values[1];
	float c = coefficientsPlaneFst->values[2];
	float d = coefficientsPlaneFst->values[3];
	if (std::fabs(c) < 1e-6f) {
		EmitEvent(400, "FAILED_TO_OBTAIN_THE_PLANE");
		return false;
	}
	heightTemp = std::fabs(d / c);
	char buffer[10];
	snprintf(buffer, sizeof(buffer), "%.2f", heightTemp);
	EmitEvent(201, buffer);

	double cosx, sinx;
	double dis = sqrt(pow(a, 2) + pow(b, 2) + pow(c, 2));
	if (dis < 1e-6) {
		EmitEvent(400, "FAILED_TO_OBTAIN_THE_PLANE");
		return false;
	}
	cosx = sqrt(pow(a, 2) + pow(c, 2)) / dis;
	sinx = b / dis;
	transform_beginX(1, 1) = cosx;
	transform_beginX(1, 2) = -sinx;
	transform_beginX(2, 1) = sinx;
	transform_beginX(2, 2) = cosx;

	transform_endX(1, 1) = cosx;
	transform_endX(1, 2) = sinx;
	transform_endX(2, 1) = -sinx;
	transform_endX(2, 2) = cosx;


	pcl::PointCloud<pcl::PointXYZ>::Ptr transformed_cloud(new pcl::PointCloud<pcl::PointXYZ>());
	pcl::PointCloud<pcl::PointXYZ>::Ptr transformed_cloud_2(new pcl::PointCloud<pcl::PointXYZ>());

	pcl::transformPointCloud(*output_cloud, *transformed_cloud, transform_beginX);
	//pcl::transformPointCloud(*transformed_cloud_2, *transformed_cloud, transform_3);

	pcl::PointIndices::Ptr inliersPlaneX(new pcl::PointIndices());
	segPlane.setInputCloud(transformed_cloud);
	segPlane.segment(*inliersPlaneX, *coefficientsPlaneSed);
	if (inliersPlaneX->indices.size() == 0) {
		EmitEvent(400, "FAILED_TO_OBTAIN_THE_PLANE");
		return false;
	}
	if (coefficientsPlaneSed->values.size() < 4) {
		EmitEvent(400, "FAILED_TO_OBTAIN_THE_PLANE");
		return false;
	}
	float a1 = coefficientsPlaneSed->values[0];
	float b1 = coefficientsPlaneSed->values[1];
	float c1 = coefficientsPlaneSed->values[2];
	float d1 = coefficientsPlaneSed->values[3];
	if (std::fabs(c1) < 1e-6f) {
		EmitEvent(400, "FAILED_TO_OBTAIN_THE_PLANE");
		return false;
	}
	heightTemp = std::fabs(d1 / c1);
	snprintf(buffer, sizeof(buffer), "%.2f", heightTemp); // 安全截断格式输出
	EmitEvent(202, buffer);

	double dis1 = sqrt(pow(a1, 2) + pow(b1, 2) + pow(c1, 2));
	if (dis1 < 1e-6) {
		EmitEvent(400, "FAILED_TO_OBTAIN_THE_PLANE");
		return false;
	}
	double cosy = c1 / dis1;
	double siny = sqrt(pow(a1, 2) + pow(b1, 2)) / dis1;
	transform_beginY(0, 0) = cosy;
	transform_beginY(0, 2) = siny;
	transform_beginY(2, 0) = -siny;
	transform_beginY(2, 2) = cosy;

	transform_endY(0, 0) = cosy;
	transform_endY(0, 2) = -siny;
	transform_endY(2, 0) = siny;
	transform_endY(2, 2) = cosy;

	pcl::transformPointCloud(*transformed_cloud, *transformed_cloud_2, transform_beginY);
	segPlane.setInputCloud(transformed_cloud_2);
	segPlane.segment(*inliersPlaneX, *coefficientsPlaneSed);
	if (inliersPlaneX->indices.size() == 0) {
		EmitEvent(400, "FAILED_TO_OBTAIN_THE_PLANE");
		return false;
	}

	if (coefficientsPlaneSed->values.size() < 4 || std::fabs(coefficientsPlaneSed->values[2]) < 1e-6f) {
		EmitEvent(400, "FAILED_TO_OBTAIN_THE_PLANE");
		return false;
	}
	heightTempFirst = std::fabs(coefficientsPlaneSed->values[3] / coefficientsPlaneSed->values[2]);
	snprintf(buffer, sizeof(buffer), "%.2f", heightTempFirst); // 安全截断格式输出
	EmitEvent(203, buffer);

	if (heightTempFirst > heightTemp) {
		pcl::transformPointCloud(*transformed_cloud, *transformed_cloud_2, transform_endY);
		segPlane.setInputCloud(transformed_cloud_2);
		segPlane.segment(*inliersPlaneX, *coefficientsPlaneSed);
		if (inliersPlaneX->indices.size() == 0) {
			EmitEvent(400, "FAILED_TO_OBTAIN_THE_PLANE");
			return false;
		}
		if (coefficientsPlaneSed->values.size() < 4 || std::fabs(coefficientsPlaneSed->values[2]) < 1e-6f) {
			EmitEvent(400, "FAILED_TO_OBTAIN_THE_PLANE");
			return false;
		}
		heightTemp = std::fabs(coefficientsPlaneSed->values[3] / coefficientsPlaneSed->values[2]);
		snprintf(buffer, sizeof(buffer), "%.2f", heightTemp); // 安全截断格式输出
		EmitEvent(204, buffer);
		heightTempFirstFlag = false;
	} else {
		heightTemp = heightTempFirst;
	}
	return true;
}



Point depthBottom[4];
Point depthTop[4];
int npt[1] = { 4 };
void onNewFrame(AS_CAM_PTR pCamera, const AS_SDK_Data_s *pstData, void *privateData)
{
	if (pstData->depthImg.size > 0) {
		cv::Mat depthImage = cv::Mat(pstData->depthImg.height, pstData->depthImg.width, CV_16UC1,
			pstData->depthImg.data);
		cv::Mat depth_img_pseudo_color;

		double minVal;
		double maxVal;
		cv::minMaxIdx(depthImage, &minVal, &maxVal);
		cv::Mat grayImage;
		double alpha = maxVal > minVal ? 255.0 / (maxVal - minVal) : 0.0;
		depthImage.convertTo(grayImage, CV_8UC1, alpha, -alpha * minVal);
		cv::applyColorMap(grayImage, depthImage, cv::COLORMAP_HOT);
		rectangle(depthImage, Point(backLeftUp.x, backLeftUp.y), Point(backLeftUp.x + backImageWidth, backLeftUp.y + backImageHeight), Scalar(0, 255, 0));
		rectangle(depthImage, Point(safeLeftUp.x, safeLeftUp.y), Point(safeLeftUp.x + safeImageWidth, safeLeftUp.y + safeImageHeight), Scalar(255, 0, 0));
		
		{
			std::vector<cv::Point> depthBoxPoints;
			{
				boost::lock_guard<boost::mutex> lock(g_depthBoxPointsMutex);
				depthBoxPoints = g_depthBoxPoints;
			}
			if (depthBoxPoints.size() == 8) {
				depthTop[0] = depthBoxPoints[0];
				depthTop[1] = depthBoxPoints[1];
				depthTop[2] = depthBoxPoints[2];
				depthTop[3] = depthBoxPoints[3];
				const Point* pt[1] = { depthTop };
				polylines(depthImage, pt, npt, 1, 1, Scalar(0, 255, 0), 2);
				depthBottom[0] = depthBoxPoints[4];
				depthBottom[1] = depthBoxPoints[5];
				depthBottom[2] = depthBoxPoints[6];
				depthBottom[3] = depthBoxPoints[7];
				const Point* ptx[1] = { depthBottom };
				polylines(depthImage, ptx, npt, 1, 1, Scalar(0, 0, 255), 2);
			}
		}
		if (getdepth && callbackdepth) {
			std::vector<unsigned char> buff;
			cv::imencode(".bmp", depthImage, buff);
			callbackdepth(buff.data(), static_cast<int32_t>(buff.size()));
		}
	}

	if (pstData->rgbImg.size > 0) {
		cv::Mat rgbImage = cv::Mat(pstData->rgbImg.height, pstData->rgbImg.width, CV_8UC3,pstData->rgbImg.data);
		{
			std::vector<cv::Point> rgbHighPoints;
			{
				boost::lock_guard<boost::mutex> lock(g_rgbHighPointsMutex);
				rgbHighPoints = g_rgbHighPoints;
			}
			if (!rgbHighPoints.empty()) {
				Mat overlay = rgbImage.clone();
				for (const cv::Point& highPoint : rgbHighPoints) {
					circle(overlay, highPoint, 3, Scalar(0, 0, 255), -1);
				}
				addWeighted(overlay, 0.3, rgbImage, 0.7, 0, rgbImage);
			}
		}
		if (getcolor && callbackcolor) {
			std::vector<unsigned char> buff;
			cv::imencode(".bmp", rgbImage, buff);
			callbackcolor(buff.data(), static_cast<int32_t>(buff.size()));
		}
	}

	// 耗时计算投递到 worker 线程，不阻塞采集回调
	if ((callBackGround.load() || getVol.load()) && pstData->pointCloud.size > 0) {
		const bool requestBackground = callBackGround.exchange(false);
		const bool requestVolume = getVol.exchange(false);
		if (!requestBackground && !requestVolume) return;

		size_t point_count = pstData->pointCloud.size / (sizeof(float) * 3);
		int w = pstData->pointCloud.width, h = pstData->pointCloud.height;
		const float* raw = static_cast<const float*>(pstData->pointCloud.data);
		CloudTask t;
		t.mode = requestBackground ? TaskMode_BackGround : TaskMode_GetVol;
		t.width = w; t.height = h;
		t.pointData.assign(raw, raw + point_count * 3);
		StartWorkerIfNeeded();
		{
			boost::lock_guard<boost::mutex> lock(g_queueMutex);
			std::queue<CloudTask> prioritizedTasks;
			CloudTask pendingVolumeTask;
			bool hasPendingVolumeTask = false;
			while (!g_taskQueue.empty()) {
				CloudTask queuedTask = std::move(g_taskQueue.front());
				g_taskQueue.pop();
				if (queuedTask.mode == TaskMode_GetVol) {
					pendingVolumeTask = std::move(queuedTask);
					hasPendingVolumeTask = true;
				}
				else {
					prioritizedTasks.push(std::move(queuedTask));
				}
			}

			if (t.mode == TaskMode_BackGround) {
				prioritizedTasks.push(std::move(t));
				if (hasPendingVolumeTask) {
					prioritizedTasks.push(std::move(pendingVolumeTask));
				}
			}
			else {
				// 新测量帧替换所有尚未处理的旧测量帧；背景任务始终排在它前面。
				prioritizedTasks.push(std::move(t));
			}
			g_taskQueue.swap(prioritizedTasks);
		}
		g_queueCond.notify_one();
	}
	if (getFirstPoints) {
		getFirstPoints = false;
		memset(&m_cam_parameter, 0, sizeof(AS_CAM_Parameter_s));
		int ret = AS_SDK_GetCamParameter(newdev, &m_cam_parameter);
		if (ret == 0) {
			fxir = m_cam_parameter.fxir;
			fyir = m_cam_parameter.fyir;
			cxir = m_cam_parameter.cxir;
			cyir = m_cam_parameter.cyir;
			fxrgb = m_cam_parameter.fxrgb;
			fyrgb = m_cam_parameter.fyrgb;
			cxrgb = m_cam_parameter.cxrgb;
			cyrgb = m_cam_parameter.cyrgb;
		}
		EmitEvent(0, "CAMERA_OPEN_SUCCESS");

	}
}

void onAttached(AS_CAM_ATTR_S *attr, void *privateData)
{
	int ret = AS_SDK_CreateCamHandle(newdev, attr);
	if (ret != 0) {
		EmitEvent(-2, "CREATE_HANDLE_FAILED");
		return;
	}
	AS_SDK_CAM_MODEL_E m_cam_type = AS_SDK_CAM_MODEL_HP60C;
	AS_SDK_GetCameraModel(newdev, m_cam_type);
	AS_CAM_Stream_Cb_s streamCallback;
	streamCallback.callback = onNewFrame;
	streamCallback.privateData = privateData;
	std::string filename = (alignedAndOrdered == 1) ? "AlignedAndOrdered.json" : "NotAlignedAndOrdered.json";
	ret = AS_SDK_OpenCamera(newdev, filename.c_str());
	if (ret < 0) {
		AS_SDK_DestoryCamHandle(newdev);
		newdev = nullptr;
		EmitEvent(-2, "OPEN_CAMERA_FAILED");
		return;
	}
	char sn_buff[64] = { 0 };
	ret = AS_SDK_GetSerialNumber(newdev, sn_buff, sizeof(sn_buff));
	if (ret == 0) EmitEvent(301, sn_buff);
	ret = AS_SDK_RegisterStreamCallback(newdev, &streamCallback);
	ret = AS_SDK_StartStream(newdev, 0);
	if (ret < 0) {
		EmitEvent(-2, "START_STREAM_FAILED");
		return;
	}
	g_appState = AppState_Capturing;
	EmitEvent(0, "CAMERA_CONNECTED");
}


SIEANS_STATUS AppInit(void *buf)
{
	if (g_appState != AppState_Uninit) {
		EmitEvent(-999, "ALREADY_INITED");
		return -1;
	}
	Setting* setting = (Setting*)buf;
	if (setting != nullptr) {
		backDistanceThreshold = setting->backDistanceThreshold;
		backMaxIterations = setting->backMaxIterations;
		heightFilter = setting->heightFilter;
		heightAlarmCount = setting->heightAlarmCount;
		volSize = setting->volSize;
		outlierRemovalRadiusSearch = setting->outlierRemovalRadiusSearch;
		outlierRemovalMinNeighborsInRadius = setting->outlierRemovalMinNeighborsInRadius;
		checkROILength = setting->checkROILength;
		checkROIWidth = setting->checkROIWidth;
		filterHeightUpper = setting->filterHeightUpper;
		filterHeightDown = setting->filterHeightDown;
		cantainrLength = setting->cantainrLength;
		cantainrWidth = setting->cantainrWidth;
		cantainrHeight = setting->cantainrHeight;
		fixLength = setting->fixLength;
		fixWidth = setting->fixWidth;
		alignedAndOrdered = setting->alignedAndOrdered;
	}
	int ret = AS_SDK_Init();
	if (ret > 0) {
		EmitEvent(-999, "SDK_INIT_ERROR");
		return -1;
	}
	char sdkVersion[64] = { 0 };
	ret = AS_SDK_GetSwVersion(sdkVersion, sizeof(sdkVersion));
	if (ret == 0) EmitEvent(300, sdkVersion);
	g_appState = AppState_Inited;
	return 0;
}


SIEANS_STATUS  AppDataModuleEnable(PropertyID grabModule, AppPm_Cb callback)
{
	switch (grabModule) {
	case I_PROPERTY_bool_GRAB_PM:
		callbackpm = callback;
		break;
	}
	return 0;
}

SIEANS_STATUS  AppModuleEnable(PropertyID grabModule, App_Cb callback)
{
	switch (grabModule) {
		case I_PROPERTY_bool_GRAB_DEPTH:
			getdepth = true;
			callbackdepth = callback;
			break;
		case I_PROPERTY_bool_GRAB_COLOR:
			getcolor = true;
			callbackcolor = callback;
			break;
		}
	return 0;
}


SIEANS_STATUS  AppSetEventCallback(AppEvent_Cb callback)
{
	g_eventCallback = callback;
	return 0;
}

SIEANS_STATUS AppConnect(void)
{
	if (g_appState != AppState_Inited) {
		EmitEvent(-998, "NOT_INITED_OR_ALREADY_LISTENING");
		return -1;
	}
	AS_LISTENER_CALLBACK_S listener = { 0 };
	listener.onAttached = onAttached;
	listener.onDetached = onDetached;
	listener.privateData = nullptr;
	int ret = AS_SDK_StartListener(listener, AS_LISTENNER_TYPE_USB, true);
	if (ret != 0) {
		EmitEvent(-998, "START_LISTENER_FAILED");
		return -1;
	}
	g_appState = AppState_Listening;
	return 0;
}

// 通过 GetCameraList 直连第一台相机，不走热插拔，可避免冷启动 OpenCamera -82
SIEANS_STATUS AppConnectByList(void)
{
	if (g_appState != AppState_Inited) {
		EmitEvent(-998, "NOT_INITED");
		return -1;
	}
	if (newdev != nullptr) {
		EmitEvent(-998, "ALREADY_CONNECTED");
		return -1;
	}
	AS_SDK_FreeCameraList(devList);
	AS_SDK_GetCameraList(devList);
	if (devList.empty()) {
		EmitEvent(-999, "CAMERA_NOT_FOUND");
		return -1;
	}
	newdev = devList.front();
	std::string filename = (alignedAndOrdered == 1) ? "AlignedAndOrdered.json" : "NotAlignedAndOrdered.json";
	int ret = AS_SDK_OpenCamera(newdev, filename.c_str());
	if (ret < 0) {
		Sleep(1500);
		ret = AS_SDK_OpenCamera(newdev, filename.c_str());
	}
	if (ret < 0) {
		newdev = nullptr;
		EmitEvent(-2, "OPEN_CAMERA_FAILED");
		return -1;
	}
	char sn_buff[64] = { 0 };
	ret = AS_SDK_GetSerialNumber(newdev, sn_buff, sizeof(sn_buff));
	if (ret == 0) EmitEvent(301, sn_buff);
	AS_CAM_Stream_Cb_s streamCallback;
	streamCallback.callback = onNewFrame;
	streamCallback.privateData = nullptr;
	ret = AS_SDK_RegisterStreamCallback(newdev, &streamCallback);
	if (ret != 0) {
		EmitEvent(-2, "REGISTER_STREAM_CB_FAILED");
		AS_SDK_CloseCamera(newdev);
		AS_SDK_DestoryCamHandle(newdev);
		newdev = nullptr;
		return -1;
	}
	ret = AS_SDK_StartStream(newdev, 0);
	if (ret < 0) {
		EmitEvent(-2, "START_STREAM_FAILED");
		AS_SDK_CloseCamera(newdev);
		AS_SDK_DestoryCamHandle(newdev);
		newdev = nullptr;
		return -1;
	}
	g_appState = AppState_Capturing;
	EmitEvent(0, "CAMERA_CONNECTED");
	return 0;
}

SIEANS_STATUS AppDisconnect(void)
{
	AS_SDK_StopListener();
	if (newdev != nullptr) {
		AS_SDK_StopStream(newdev, 0);
		AS_SDK_CloseCamera(newdev);
		AS_SDK_DestoryCamHandle(newdev);
		newdev = nullptr;
	}
	g_appState = AppState_Inited;
	return 0;
}

SIEANS_STATUS AppSetAutoReconnect(int32_t enable)
{
	g_autoReconnect = (enable ? 1 : 0);
	return 0;
}

SIEANS_STATUS AppGetState(AppState* outState)
{
	if (outState == nullptr) return -1;
	*outState = g_appState;
	return 0;
}

SIEANS_STATUS AppStartCapture(void)
{
	if (newdev == nullptr) {
		EmitEvent(-997, "NO_DEVICE");
		return -1;
	}
	if (g_appState == AppState_Capturing) return 0;
	int ret = AS_SDK_StartStream(newdev, 0);
	if (ret != 0) {
		EmitEvent(-997, "START_STREAM_FAILED");
		return -1;
	}
	g_appState = AppState_Capturing;
	return 0;
}

SIEANS_STATUS AppStopCapture(void)
{
	if (newdev == nullptr) return 0;
	AS_SDK_StopStream(newdev, 0);
	g_appState = AppState_Connected;
	return 0;
}

SIEANS_STATUS AppRelease(void)
{
	StopWorker();
	AS_SDK_StopListener();
	if (newdev != nullptr) {
		AS_SDK_StopStream(newdev, 0);
		AS_SDK_CloseCamera(newdev);
		AS_SDK_DestoryCamHandle(newdev);
		newdev = nullptr;
	}
	AS_SDK_FreeCameraList(devList);
	AS_SDK_Deinit();
	g_appState = AppState_Uninit;
	EmitEvent(999, "CAMERA_DISPOSE_SUCCESS");
	return 0;
}

SIEANS_STATUS AppStart(void)
{
	SIEANS_STATUS status = AppConnectByList();
	if (status == 0) return 0;

	return AppConnect();
}

SIEANS_STATUS AppStop(void)
{
	AppStopCapture();
	return AppDisconnect();
}

SIEANS_STATUS  AppGetLoop(bool SetBackGround, bool GetHeightGround, int mode)
{
	if (SetBackGround) {
		callBackGround.store(true);
	}
	else {
		getVol.store(GetHeightGround);
	}
	return 0;
}

// AppStop 已在上方实现为 AppStopCapture + AppDisconnect

SIEANS_STATUS  AppCalcOnce()
{

	return 0;
}

SIEANS_STATUS  AppReadProperty(PropertyID prop_id, void * buf, int32_t buflen)
{
	switch (prop_id) {

	}
	return 0;
}

SIEANS_STATUS  AppWriteProperty(PropertyID prop_id, void * buf, int32_t buflen)
{
	
	RearInfo* back;
	RearInfo* safe;
	Setting* setting;
	switch (prop_id) {
	case I_PROPERTY_int_ALL_SETTING:
		setting = (Setting*)buf;
		//平面拟合
		backDistanceThreshold = setting->backDistanceThreshold;
		backMaxIterations = setting->backMaxIterations;
		//底部滤波
		heightFilter = setting->heightFilter;
		heightAlarmCount = setting->heightAlarmCount;
		//体素滤波
		volSize = setting->volSize;
		//半径滤波
		outlierRemovalRadiusSearch = setting->outlierRemovalRadiusSearch;
		outlierRemovalMinNeighborsInRadius = setting->outlierRemovalMinNeighborsInRadius;

		//检测区域百分比长和宽
		checkROILength = setting->checkROILength;
		checkROIWidth = setting->checkROIWidth;

		//截取箱子边沿
		filterHeightUpper = setting->filterHeightUpper;
		filterHeightDown = setting->filterHeightDown;

		cantainrLength = setting->cantainrLength;
		cantainrWidth = setting->cantainrWidth;
		cantainrHeight = setting->cantainrHeight;
		alignedAndOrdered = setting->alignedAndOrdered;
		fixLength = setting->fixLength;
		fixWidth = setting->fixWidth;
		break;
	case I_PROPERTY_int_BACK_GROUND_AREA:
		back = (RearInfo*)buf;
		//背景区
		backLeftUp.x = back->left;
		backLeftUp.y = back->top;
		//安全区
		backImageWidth = back->width;
		backImageHeight = back->height;

		break;

	case I_PROPERTY_int_SAFE_GROUND_AREA:
		safe = (RearInfo*)buf;
		//背景区
		safeLeftUp.x = safe->left;
		safeLeftUp.y = safe->top;
		//安全区
		safeImageWidth = safe->width;
		safeImageHeight = safe->height;
		break;

	case I_PROPERTY_bool_SHOW_BACK:
		showBack = buf ? (*(bool*)buf) : false;
		break;
	case I_PROPERTY_bool_SHOW_SAFE:
		showSafe = buf ? (*(bool*)buf) : false;
		break;
	}
	return 0;
}

SIEANS_STATUS AppDeinit(void)
{
	return AppRelease();
}
