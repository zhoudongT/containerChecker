// pch.cpp: 与预编译标头对应的源文件

#include "framework.h"
#include "pch.h"
#include <cmath>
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
static bool g_devFromList = false;
static AppState g_appState = AppState_Uninit;
static int32_t g_autoReconnect = 1;

// 相机内参（仅用于坐标转换）
static float fxir = 0.00f, fyir = 0.00f, cxir = 0.00f, cyir = 0.00f;
static float fxrgb = 0.00f, fyrgb = 0.00f, cxrgb = 0.00f, cyrgb = 0.00f;
std::list<AS_CAM_PTR> devList;

static boost::atomic<bool> callBackGround(false);
static boost::atomic<bool> getVol(false);
static boost::atomic<bool> g_bgCalibrated(false);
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
	float topMarginLength;    // 顶面长轴单边切边 (mm)，默认 40.0f
	float topMarginWidth;     // 顶面短轴单边切边 (mm)，默认 20.0f
	float bottomMarginLength; // 底面长轴单边切边 (mm)，默认 75.0f
	float bottomMarginWidth;  // 底面短轴单边切边 (mm)，默认 55.0f
};
static_assert(sizeof(Setting) == 84, "Setting must be 84 bytes");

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
static float topMarginLength = 40.0f;
static float topMarginWidth = 20.0f;
static float bottomMarginLength = 75.0f;
static float bottomMarginWidth = 55.0f;

static bool showBack = true, showSafe = true;
static bool getcolor = false, getdepth = false, getpm = false;
static cv::Point backLeftUp(100, 100), safeLeftUp(100, 100);
static int backImageWidth = 100, backImageHeight = 100, safeImageWidth = 100, safeImageHeight = 100;

static std::vector<cv::Point> g_depthBoxPoints;
static boost::mutex g_depthBoxPointsMutex;
static std::vector<cv::Point> g_rgbHighPoints;
static boost::mutex g_rgbHighPointsMutex;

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
	try {
		if (g_eventCallback)
		{
			g_eventCallback(id, msg);
		}
	} catch (...) {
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
	g_devFromList = false;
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
static float scaleXTemp = 1.0f;
static float scaleYTemp = 1.0f;
static float point[3];

#pragma managed(push, off)
// 在 worker 线程中调用；绘制点分别加锁发布。成功返回 ContainerInfo* 由调用方 callbackpm 后 delete，失败返回 nullptr
static ContainerInfo* CalBackPoints(const float* raw_data, size_t point_count, int widthImage, int heightImage, pcl::PointCloud<pcl::PointXYZ>& output_cloud) {
	if (point_count == 0 || raw_data == nullptr || widthImage <= 0 || heightImage <= 0) return nullptr;
	const size_t imagePointCount = static_cast<size_t>(widthImage) * static_cast<size_t>(heightImage);
	if (point_count < imagePointCount) return nullptr;

	clock_t start = clock();
	output_cloud.clear();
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
		int ix = static_cast<int>(std::floor(point.x / leaf_size));
		int iy = static_cast<int>(std::floor(point.y / leaf_size));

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
	// 创建PassThrough过滤器对象
	pcl::PassThrough<pcl::PointXYZ> pass;
	pass.setInputCloud(top_view_cloud);
	pass.setFilterFieldName("z");  // 设置过滤轴为Z轴
	pass.setFilterLimits(heightTemp - cantainrHeight - filterHeightUpper, heightTemp - cantainrHeight + filterHeightDown);  // 设置Z轴上的范围，例如从0到1米
	// pass.setFilterLimitsNegative (true);  // 如果想要获取范围外的点云，设为true
	pass.filter(*cloud_filtered);

	if (cloud_filtered->points.size() > 1000) {
		pass.setFilterLimits(heightTemp - cantainrHeight - filterHeightUpper, heightTemp);  // 设置Z轴上的范围，例如从0到1米
		pass.filter(*cloud_filteredinside);

		float upperZLimit = heightTemp - cantainrHeight - heightFilter;
		if (upperZLimit > 10.0f) {
			pass.setFilterLimits(10.0f, upperZLimit);
			pass.filter(*cloud_filteredupper);
		}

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
			minRect = minAreaRect(hullContour);
			// 将点旋转到最小外接矩形局部坐标，并按高度线性插值顶口与底面净尺寸。
			const float outerW = minRect.size.width;
			const float outerH = minRect.size.height;
			const float angleRad = static_cast<float>(minRect.angle * CV_PI / 180.0);
			const float cosA = std::cos(-angleRad);
			const float sinA = std::sin(-angleRad);
			const float zTop = heightTemp - cantainrHeight;
			const float effTopL = std::max(0.0f, topMarginLength);
			const float effTopW = std::max(0.0f, topMarginWidth);
			const float effBotL = std::max(0.0f, bottomMarginLength);
			const float effBotW = std::max(0.0f, bottomMarginWidth);
			const bool widthIsLongAxis = (outerW >= outerH);
			const float topTrimW = widthIsLongAxis ? effTopL : effTopW;
			const float topTrimH = widthIsLongAxis ? effTopW : effTopL;
			const float botTrimW = widthIsLongAxis ? effBotL : effBotW;
			const float botTrimH = widthIsLongAxis ? effBotW : effBotL;
			const float topW = std::max(10.0f, outerW - 2.0f * topTrimW);
			const float topH = std::max(10.0f, outerH - 2.0f * topTrimH);
			const float botW = std::max(10.0f, outerW - 2.0f * botTrimW);
			const float botH = std::max(10.0f, outerH - 2.0f * botTrimH);
			realWidth = outerW;
			realHeight = outerH;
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
			pcl::PointCloud<pcl::PointXYZ>::Ptr cloud_upper_inside(new pcl::PointCloud<pcl::PointXYZ>());
			for (const auto& point : cloud_filteredupper->points) {
				const float dx = point.x - minRect.center.x;
				const float dy = point.y - minRect.center.y;
				const float u = dx * cosA - dy * sinA;
				const float v = dx * sinA + dy * cosA;
				if (std::fabs(u) <= 0.5f * topW && std::fabs(v) <= 0.5f * topH) {
					cloud_upper_inside->push_back(point);
				}
			}
			pcl::PointCloud<pcl::PointXYZ>::Ptr cloud_upper_clean;
			if (!cloud_upper_inside->empty()
				&& outlierRemovalRadiusSearch > 0.0f
				&& outlierRemovalMinNeighborsInRadius > 0) {
				cloud_upper_clean.reset(new pcl::PointCloud<pcl::PointXYZ>());
				pcl::RadiusOutlierRemoval<pcl::PointXYZ> upperOutrem;
				upperOutrem.setInputCloud(cloud_upper_inside);
				upperOutrem.setRadiusSearch(outlierRemovalRadiusSearch);
				upperOutrem.setMinNeighborsInRadius(outlierRemovalMinNeighborsInRadius);
				upperOutrem.filter(*cloud_upper_clean);
			}
			else {
				cloud_upper_clean = cloud_upper_inside;
			}

			for (int j = 0; j < cloud_filteredinside->points.size(); ++j) {
				const pcl::PointXYZ& pt = cloud_filteredinside->points[j];
				const float dx = pt.x - minRect.center.x;
				const float dy = pt.y - minRect.center.y;
				const float u = dx * cosA - dy * sinA;
				const float v = dx * sinA + dy * cosA;
				float t = (cantainrHeight > 1e-3f) ? ((pt.z - zTop) / cantainrHeight) : 0.0f;
				t = std::max(0.0f, std::min(t, 1.0f));
				const float halfW = 0.5f * (topW + t * (botW - topW));
				const float halfH = 0.5f * (topH + t * (botH - topH));
				const bool inside = std::fabs(u) <= halfW && std::fabs(v) <= halfH;
				if (inside) {
					cloud_out_filteredfilter->push_back(pt);
					if ((heightTemp - pt.z) > heightFilter) {
						heightAddCount++;
						float heightTT = (heightTemp - pt.z);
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
			// 棱台体积 V = H / 3 * (A_top + A_bottom + sqrt(A_top * A_bottom))。
			double nomTopL = std::max(10.0, static_cast<double>(cantainrLength) - 2.0 * effTopL);
			double nomTopW = std::max(10.0, static_cast<double>(cantainrWidth) - 2.0 * effTopW);
			double nomBotL = std::max(10.0, static_cast<double>(cantainrLength) - 2.0 * effBotL);
			double nomBotW = std::max(10.0, static_cast<double>(cantainrWidth) - 2.0 * effBotW);
			double areaTop = nomTopL * nomTopW;
			double areaBot = nomBotL * nomBotW;
			double denom = (static_cast<double>(cantainrHeight) / 3.0)
				* (areaTop + areaBot + std::sqrt(areaTop * areaBot))
				/ (static_cast<double>(leaf_size) * static_cast<double>(leaf_size));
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
			containerInfo->highFlag = (cloud_upper_clean->points.size() > static_cast<size_t>(std::max(0, heightAlarmCount)));

			pcl::PointCloud<pcl::PointXYZ>::Ptr transformed_cloud_XBTOP(new pcl::PointCloud<pcl::PointXYZ>());
			transformed_cloud_XBTOP->width = 1;
			transformed_cloud_XBTOP->height = 8;
			transformed_cloud_XBTOP->resize(transformed_cloud_XBTOP->width*transformed_cloud_XBTOP->height);

			cv::RotatedRect topRect(minRect.center, cv::Size2f(topW, topH), minRect.angle);
			cv::RotatedRect botRect(minRect.center, cv::Size2f(botW, botH), minRect.angle);
			cv::Point2f topVerts[4];
			cv::Point2f botVerts[4];
			topRect.points(topVerts);
			botRect.points(botVerts);
			transformed_cloud_XBTOP->points[0].x = topVerts[0].x;
			transformed_cloud_XBTOP->points[0].y = topVerts[0].y;
			transformed_cloud_XBTOP->points[0].z = zTop;

			transformed_cloud_XBTOP->points[1].x = topVerts[1].x;
			transformed_cloud_XBTOP->points[1].y = topVerts[1].y;
			transformed_cloud_XBTOP->points[1].z = zTop;


			transformed_cloud_XBTOP->points[2].x = topVerts[2].x;
			transformed_cloud_XBTOP->points[2].y = topVerts[2].y;
			transformed_cloud_XBTOP->points[2].z = zTop;


			transformed_cloud_XBTOP->points[3].x = topVerts[3].x;
			transformed_cloud_XBTOP->points[3].y = topVerts[3].y;
			transformed_cloud_XBTOP->points[3].z = zTop;
				

			transformed_cloud_XBTOP->points[4].x = botVerts[0].x;
			transformed_cloud_XBTOP->points[4].y = botVerts[0].y;
			transformed_cloud_XBTOP->points[4].z = heightTemp;

			transformed_cloud_XBTOP->points[5].x = botVerts[1].x;
			transformed_cloud_XBTOP->points[5].y = botVerts[1].y;
			transformed_cloud_XBTOP->points[5].z = heightTemp;


			transformed_cloud_XBTOP->points[6].x = botVerts[2].x;
			transformed_cloud_XBTOP->points[6].y = botVerts[2].y;
			transformed_cloud_XBTOP->points[6].z = heightTemp;


			transformed_cloud_XBTOP->points[7].x = botVerts[3].x;
			transformed_cloud_XBTOP->points[7].y = botVerts[3].y;
			transformed_cloud_XBTOP->points[7].z = heightTemp;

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

			for (const auto& point : cloud_upper_clean->points) {
				transformed_cloud_XB->push_back(point);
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
			{
				boost::lock_guard<boost::mutex> lock(g_depthBoxPointsMutex);
				g_depthBoxPoints.clear();
			}
			{
				boost::lock_guard<boost::mutex> lock(g_rgbHighPointsMutex);
				g_rgbHighPoints.clear();
			}
			EmitEvent(400, "CANTAINER_EMPTY");
		}
	} else {
		{
			boost::lock_guard<boost::mutex> lock(g_depthBoxPointsMutex);
			g_depthBoxPoints.clear();
		}
		{
			boost::lock_guard<boost::mutex> lock(g_rgbHighPointsMutex);
			g_rgbHighPoints.clear();
		}
		EmitEvent(400, "NO_CANTAINER");
	}
	return nullptr;
}
#pragma managed(pop)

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
		try {
		const float* raw = t.pointData.empty() ? nullptr : t.pointData.data();
		size_t point_count = t.pointData.size() / 3;
		pcl::PointCloud<pcl::PointXYZ>::Ptr cloud(new pcl::PointCloud<pcl::PointXYZ>);
		pcl::PointCloud<pcl::PointXYZ> cloudSource;
		if (t.mode == TaskMode_BackGround) {
			if (ConvertToPCLCloudBackGround(raw, t.width, t.height, cloud)) {
				g_bgCalibrated = true;
				getBackZoom = true;
				ContainerInfo* bgInfo = CalBackPoints(raw, point_count, t.width, t.height, cloudSource);
				if (bgInfo) delete bgInfo;
				EmitEvent(0, "Ready");
			}
			else {
				g_bgCalibrated = false;
			}
		} else if (t.mode == TaskMode_GetVol) {
			if (!g_bgCalibrated.load()) continue;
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
		} catch (...) {
			if (t.mode == TaskMode_BackGround) {
				g_bgCalibrated = false;
			}
			EmitEvent(400, "FAILED_TO_OBTAIN_THE_PLANE");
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

#pragma managed(push, off)
bool ConvertToPCLCloudBackGround(const float* raw_data, int width, int height, pcl::PointCloud<pcl::PointXYZ>::Ptr output_cloud) {
	try {
	if (raw_data == nullptr || width <= 0 || height <= 0 || output_cloud == nullptr) return false;
	bool capturedNewBackground = false;
	Eigen::Matrix4f localBeginX = Eigen::Matrix4f::Identity();
	Eigen::Matrix4f localEndX = Eigen::Matrix4f::Identity();
	Eigen::Matrix4f localBeginY = Eigen::Matrix4f::Identity();
	Eigen::Matrix4f localEndY = Eigen::Matrix4f::Identity();
	float localHeightTemp = 0.0f;
	float localHeightTempFirst = 0.0f;
	bool localHeightTempFirstFlag = true;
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
		capturedNewBackground = true;
	}
	const int backStartX = std::max(0, std::min(width, backLeftUp.x));
	const int backStartY = std::max(0, std::min(height, backLeftUp.y));
	const int backEndX = static_cast<int>(std::max<int64_t>(0, std::min<int64_t>(
		width, static_cast<int64_t>(backLeftUp.x) + std::max(0, backImageWidth))));
	const int backEndY = static_cast<int>(std::max<int64_t>(0, std::min<int64_t>(
		height, static_cast<int64_t>(backLeftUp.y) + std::max(0, backImageHeight))));
	output_cloud->clear();
	for (int i = 0; i < height; i++)
	{
		for (int j = 0; j < width; j++) {
			if (i >= backStartY && i < backEndY && j >= backStartX && j < backEndX) {

				pcl::PointXYZ p;
				p.x = pclbacktemp->points[i*width + j].x;  // 毫米转米
				p.y = pclbacktemp->points[i*width + j].y;
				p.z = pclbacktemp->points[i*width + j].z;
				if (std::isfinite(p.x) && std::isfinite(p.y) &&
					std::isfinite(p.z) && p.z > 10.0f) {
					output_cloud->push_back(p);
				}
			}
		}
	}
	if (output_cloud->points.size() < 10) {
		EmitEvent(400, "FAILED_TO_OBTAIN_THE_PLANE");
		return false;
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
	if (!std::isfinite(a) || !std::isfinite(b) || !std::isfinite(c) ||
		!std::isfinite(d) || std::fabs(c) < 1e-6f) {
		EmitEvent(400, "FAILED_TO_OBTAIN_THE_PLANE");
		return false;
	}
	localHeightTemp = std::fabs(d / c);
	if (!(std::isfinite(localHeightTemp) && localHeightTemp > 10.0f &&
		localHeightTemp < 10000.0f)) {
		EmitEvent(400, "FAILED_TO_OBTAIN_THE_PLANE");
		return false;
	}
	char buffer[64];
	snprintf(buffer, sizeof(buffer), "%.2f", localHeightTemp);
	EmitEvent(201, buffer);

	double cosx, sinx;
	double dis = sqrt(pow(a, 2) + pow(b, 2) + pow(c, 2));
	if (!std::isfinite(dis) || dis < 1e-6) {
		EmitEvent(400, "FAILED_TO_OBTAIN_THE_PLANE");
		return false;
	}
	cosx = sqrt(pow(a, 2) + pow(c, 2)) / dis;
	sinx = b / dis;
	localBeginX(1, 1) = static_cast<float>(cosx);
	localBeginX(1, 2) = static_cast<float>(-sinx);
	localBeginX(2, 1) = static_cast<float>(sinx);
	localBeginX(2, 2) = static_cast<float>(cosx);

	localEndX(1, 1) = static_cast<float>(cosx);
	localEndX(1, 2) = static_cast<float>(sinx);
	localEndX(2, 1) = static_cast<float>(-sinx);
	localEndX(2, 2) = static_cast<float>(cosx);


	pcl::PointCloud<pcl::PointXYZ>::Ptr transformed_cloud(new pcl::PointCloud<pcl::PointXYZ>());
	pcl::PointCloud<pcl::PointXYZ>::Ptr transformed_cloud_2(new pcl::PointCloud<pcl::PointXYZ>());

	pcl::transformPointCloud(*output_cloud, *transformed_cloud, localBeginX);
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
	if (!std::isfinite(a1) || !std::isfinite(b1) || !std::isfinite(c1) ||
		!std::isfinite(d1) || std::fabs(c1) < 1e-6f) {
		EmitEvent(400, "FAILED_TO_OBTAIN_THE_PLANE");
		return false;
	}
	localHeightTemp = std::fabs(d1 / c1);
	if (!(std::isfinite(localHeightTemp) && localHeightTemp > 10.0f &&
		localHeightTemp < 10000.0f)) {
		EmitEvent(400, "FAILED_TO_OBTAIN_THE_PLANE");
		return false;
	}
	snprintf(buffer, sizeof(buffer), "%.2f", localHeightTemp);
	EmitEvent(202, buffer);

	double dis1 = sqrt(pow(a1, 2) + pow(b1, 2) + pow(c1, 2));
	if (!std::isfinite(dis1) || dis1 < 1e-6) {
		EmitEvent(400, "FAILED_TO_OBTAIN_THE_PLANE");
		return false;
	}
	double cosy = c1 / dis1;
	double siny = sqrt(pow(a1, 2) + pow(b1, 2)) / dis1;
	localBeginY(0, 0) = static_cast<float>(cosy);
	localBeginY(0, 2) = static_cast<float>(siny);
	localBeginY(2, 0) = static_cast<float>(-siny);
	localBeginY(2, 2) = static_cast<float>(cosy);

	localEndY(0, 0) = static_cast<float>(cosy);
	localEndY(0, 2) = static_cast<float>(-siny);
	localEndY(2, 0) = static_cast<float>(siny);
	localEndY(2, 2) = static_cast<float>(cosy);

	pcl::transformPointCloud(*transformed_cloud, *transformed_cloud_2, localBeginY);
	segPlane.setInputCloud(transformed_cloud_2);
	segPlane.segment(*inliersPlaneX, *coefficientsPlaneSed);
	if (inliersPlaneX->indices.size() == 0) {
		EmitEvent(400, "FAILED_TO_OBTAIN_THE_PLANE");
		return false;
	}

	if (coefficientsPlaneSed->values.size() < 4 ||
		!std::isfinite(coefficientsPlaneSed->values[2]) ||
		!std::isfinite(coefficientsPlaneSed->values[3]) ||
		std::fabs(coefficientsPlaneSed->values[2]) < 1e-6f) {
		EmitEvent(400, "FAILED_TO_OBTAIN_THE_PLANE");
		return false;
	}
	localHeightTempFirst = std::fabs(coefficientsPlaneSed->values[3] / coefficientsPlaneSed->values[2]);
	if (!(std::isfinite(localHeightTempFirst) && localHeightTempFirst > 10.0f &&
		localHeightTempFirst < 10000.0f)) {
		EmitEvent(400, "FAILED_TO_OBTAIN_THE_PLANE");
		return false;
	}
	snprintf(buffer, sizeof(buffer), "%.2f", localHeightTempFirst);
	EmitEvent(203, buffer);

	if (localHeightTempFirst > localHeightTemp) {
		pcl::transformPointCloud(*transformed_cloud, *transformed_cloud_2, localEndY);
		segPlane.setInputCloud(transformed_cloud_2);
		segPlane.segment(*inliersPlaneX, *coefficientsPlaneSed);
		if (inliersPlaneX->indices.size() == 0) {
			EmitEvent(400, "FAILED_TO_OBTAIN_THE_PLANE");
			return false;
		}
		if (coefficientsPlaneSed->values.size() < 4 ||
			!std::isfinite(coefficientsPlaneSed->values[2]) ||
			!std::isfinite(coefficientsPlaneSed->values[3]) ||
			std::fabs(coefficientsPlaneSed->values[2]) < 1e-6f) {
			EmitEvent(400, "FAILED_TO_OBTAIN_THE_PLANE");
			return false;
		}
		localHeightTemp = std::fabs(coefficientsPlaneSed->values[3] / coefficientsPlaneSed->values[2]);
		if (!(std::isfinite(localHeightTemp) && localHeightTemp > 10.0f &&
			localHeightTemp < 10000.0f)) {
			EmitEvent(400, "FAILED_TO_OBTAIN_THE_PLANE");
			return false;
		}
		snprintf(buffer, sizeof(buffer), "%.2f", localHeightTemp);
		EmitEvent(204, buffer);
		localHeightTempFirstFlag = false;
	} else {
		localHeightTemp = localHeightTempFirst;
	}
	if (capturedNewBackground) {
		pcl::io::savePLYFile("background.ply", *pclbacktemp);
	}
	transform_beginX.matrix() = localBeginX;
	transform_endX.matrix() = localEndX;
	transform_beginY.matrix() = localBeginY;
	transform_endY.matrix() = localEndY;
	heightTemp = localHeightTemp;
	heightTempFirst = localHeightTempFirst;
	heightTempFirstFlag = localHeightTempFirstFlag;
	return true;
	} catch (...) {
		EmitEvent(400, "FAILED_TO_OBTAIN_THE_PLANE");
		return false;
	}
}
#pragma managed(pop)



Point depthBottom[4];
Point depthTop[4];
int npt[1] = { 4 };
#pragma managed(push, off)
void onNewFrame(AS_CAM_PTR pCamera, const AS_SDK_Data_s *pstData, void *privateData)
{
	try {
	if (pstData == nullptr) return;
	if (pstData->depthImg.size > 0 && pstData->depthImg.data != nullptr && pstData->depthImg.width > 0 && pstData->depthImg.height > 0) {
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

	if (pstData->rgbImg.size > 0 && pstData->rgbImg.data != nullptr && pstData->rgbImg.width > 0 && pstData->rgbImg.height > 0) {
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
					circle(overlay, highPoint, 4, Scalar(0, 0, 255), -1);
				}
				addWeighted(overlay, 0.55, rgbImage, 0.45, 0, rgbImage);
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
		const size_t expectedPointCount = static_cast<size_t>(std::max(0, w)) *
			static_cast<size_t>(std::max(0, h));
		if (raw == nullptr || w <= 0 || h <= 0 || point_count < expectedPointCount) return;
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
	} catch (...) {
	}
}
#pragma managed(pop)

void onAttached(AS_CAM_ATTR_S *attr, void *privateData)
{
	g_devFromList = false;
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
		topMarginLength = (setting->topMarginLength >= 0.0f) ? setting->topMarginLength : 40.0f;
		topMarginWidth = (setting->topMarginWidth >= 0.0f) ? setting->topMarginWidth : 20.0f;
		bottomMarginLength = (setting->bottomMarginLength >= 0.0f) ? setting->bottomMarginLength : 75.0f;
		bottomMarginWidth = (setting->bottomMarginWidth >= 0.0f) ? setting->bottomMarginWidth : 55.0f;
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
	g_devFromList = true;
	std::string filename = (alignedAndOrdered == 1) ? "AlignedAndOrdered.json" : "NotAlignedAndOrdered.json";
	int ret = AS_SDK_OpenCamera(newdev, filename.c_str());
	if (ret < 0) {
		Sleep(1500);
		ret = AS_SDK_OpenCamera(newdev, filename.c_str());
	}
	if (ret < 0) {
		AS_SDK_StopStream(newdev, 0);
		AS_SDK_CloseCamera(newdev);
		if (g_devFromList) {
			AS_SDK_FreeCameraList(devList);
			devList.clear();
			g_devFromList = false;
		}
		else {
			AS_SDK_DestoryCamHandle(newdev);
		}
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
		AS_SDK_StopStream(newdev, 0);
		AS_SDK_CloseCamera(newdev);
		if (g_devFromList) {
			AS_SDK_FreeCameraList(devList);
			devList.clear();
			g_devFromList = false;
		}
		else {
			AS_SDK_DestoryCamHandle(newdev);
		}
		newdev = nullptr;
		return -1;
	}
	ret = AS_SDK_StartStream(newdev, 0);
	if (ret < 0) {
		EmitEvent(-2, "START_STREAM_FAILED");
		AS_SDK_StopStream(newdev, 0);
		AS_SDK_CloseCamera(newdev);
		if (g_devFromList) {
			AS_SDK_FreeCameraList(devList);
			devList.clear();
			g_devFromList = false;
		}
		else {
			AS_SDK_DestoryCamHandle(newdev);
		}
		newdev = nullptr;
		return -1;
	}
	g_appState = AppState_Capturing;
	EmitEvent(0, "CAMERA_CONNECTED");
	return 0;
}

SIEANS_STATUS AppDisconnect(void)
{
	g_bgCalibrated = false;
	AS_SDK_StopListener();
	if (newdev != nullptr) {
		AS_SDK_StopStream(newdev, 0);
		AS_SDK_CloseCamera(newdev);
		if (g_devFromList) {
			AS_SDK_FreeCameraList(devList);
			devList.clear();
			g_devFromList = false;
		}
		else {
			AS_SDK_DestoryCamHandle(newdev);
		}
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
	g_bgCalibrated = false;
	StopWorker();
	AS_SDK_StopListener();
	if (newdev != nullptr) {
		AS_SDK_StopStream(newdev, 0);
		AS_SDK_CloseCamera(newdev);
		if (g_devFromList) {
			AS_SDK_FreeCameraList(devList);
			devList.clear();
			g_devFromList = false;
		}
		else {
			AS_SDK_DestoryCamHandle(newdev);
		}
		newdev = nullptr;
	}
	if (!devList.empty()) {
		AS_SDK_FreeCameraList(devList);
		devList.clear();
	}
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
		topMarginLength = (setting->topMarginLength >= 0.0f) ? setting->topMarginLength : 40.0f;
		topMarginWidth = (setting->topMarginWidth >= 0.0f) ? setting->topMarginWidth : 20.0f;
		bottomMarginLength = (setting->bottomMarginLength >= 0.0f) ? setting->bottomMarginLength : 75.0f;
		bottomMarginWidth = (setting->bottomMarginWidth >= 0.0f) ? setting->bottomMarginWidth : 55.0f;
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
