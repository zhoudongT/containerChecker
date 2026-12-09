#include "pch.h"

#include <algorithm>
#include <array>
#include <atomic>
#include <chrono>
#include <cmath>
#include <condition_variable>
#include <cstdio>
#include <cstring>
#include <limits>
#include <list>
#include <memory>
#include <mutex>
#include <new>
#include <queue>
#include <random>
#include <string>
#include <thread>
#include <utility>
#include <vector>

namespace
{
    constexpr float kMinimumValidDepthMm = 10.0f;
    constexpr float kMaximumCoordinateMm = 3000.0f;
    constexpr int64_t kMaximumGridCellCount = 4000000;
    constexpr size_t kMaximumRansacSampleCount = 4096;

    /** 表示三维毫米坐标；点云、标定和体积计算均使用相机坐标系或调平坐标系。 */
    struct Vec3f
    {
        float x;
        float y;
        float z;
    };

    static_assert(sizeof(Vec3f) == sizeof(float) * 3, "Vec3f must be tightly packed");

    /** 表示图像中的整数像素坐标。 */
    struct Point2i
    {
        int x;
        int y;
    };

    /** 表示调平坐标系中的二维毫米坐标。 */
    struct Point2f
    {
        float x;
        float y;
    };

    /** 保存无平移的 3x3 行主序旋转矩阵。 */
    struct Mat3f
    {
        float m[9];

        /** 创建单位旋转矩阵。 */
        static Mat3f Identity()
        {
            return { 1.0f, 0.0f, 0.0f,
                     0.0f, 1.0f, 0.0f,
                     0.0f, 0.0f, 1.0f };
        }

        /** 按应用顺序组合两个旋转矩阵，返回 left * right。 */
        static Mat3f Mul(const Mat3f& left, const Mat3f& right)
        {
            Mat3f result = {};
            for (int row = 0; row < 3; ++row)
            {
                for (int column = 0; column < 3; ++column)
                {
                    result.m[row * 3 + column] =
                        left.m[row * 3] * right.m[column]
                        + left.m[row * 3 + 1] * right.m[3 + column]
                        + left.m[row * 3 + 2] * right.m[6 + column];
                }
            }
            return result;
        }

        /** 返回正交旋转矩阵的逆矩阵。 */
        Mat3f Transpose() const
        {
            return { m[0], m[3], m[6],
                     m[1], m[4], m[7],
                     m[2], m[5], m[8] };
        }

        /** 将三维向量乘以当前旋转矩阵。 */
        Vec3f MulVec(const Vec3f& point) const
        {
            return {
                m[0] * point.x + m[1] * point.y + m[2] * point.z,
                m[3] * point.x + m[4] * point.y + m[5] * point.z,
                m[6] * point.x + m[7] * point.y + m[8] * point.z
            };
        }
    };

    /** 保存归一化平面 ax + by + cz + d = 0 及其内点数。 */
    struct PlaneFit
    {
        float a;
        float b;
        float c;
        float d;
        size_t inlierCount;
    };

    /** 保存最小面积外接矩形在调平坐标系中的轴和投影范围。 */
    struct BoundingRect2f
    {
        Point2f center;
        Point2f uAxis;
        Point2f vAxis;
        float width;
        float height;
    };

    /** 与 C# P/Invoke 共享的量方结果；字段顺序和大小属于 ABI。 */
    struct ContainerInfo
    {
        float length;
        float width;
        float height;
        int32_t centerRGBX;
        int32_t centerRGBY;
        int32_t centerDepthX;
        int32_t centerDepthY;
        bool highFlag;
        float volume;
        float timeout;
        int32_t highCheckPoints;
    };

    /** 与 C# P/Invoke 共享的运行设置；所有距离均为毫米。 */
    struct Setting
    {
        float backDistanceThreshold;
        int backMaxIterations;
        float heightFilter;
        int heightAlarmCount;
        int volSize;
        float outlierRemovalRadiusSearch;
        int outlierRemovalMinNeighborsInRadius;
        float checkROILength;
        float checkROIWidth;
        float filterHeightUpper;
        float filterHeightDown;
        float cantainrLength;
        float cantainrWidth;
        float cantainrHeight;
        int alignedAndOrdered;
        float fixLength;
        float fixWidth;
        float topMarginLength;
        float topMarginWidth;
        float bottomMarginLength;
        float bottomMarginWidth;
    };

    /** 与 C# P/Invoke 共享的矩形区域，单位为像素。 */
    struct RearInfo
    {
        int top;
        int left;
        int width;
        int height;
    };

    static_assert(sizeof(ContainerInfo) == 44, "ContainerInfo must be 44 bytes");
    static_assert(sizeof(Setting) == 84, "Setting must be 84 bytes");
    static_assert(sizeof(RearInfo) == 16, "RearInfo must be 16 bytes");

    enum CloudTaskMode
    {
        TaskMode_None = 0,
        TaskMode_BackGround = 1,
        TaskMode_GetVol = 2,
        TaskMode_Exit = -1
    };

    /** 拥有一帧点云副本，确保相机回调返回后工作线程仍可安全读取。 */
    struct CloudTask
    {
        CloudTaskMode mode = TaskMode_None;
        std::vector<float> pointData;
        int width = 0;
        int height = 0;
    };

    AS_CAM_PTR g_camera = nullptr;
    bool g_deviceFromList = false;
    AppState g_appState = AppState_Uninit;
    int32_t g_autoReconnect = 1;
    std::list<AS_CAM_PTR> g_deviceList;

    std::atomic<bool> g_requestBackground(false);
    std::atomic<bool> g_requestVolume(false);
    std::atomic<bool> g_bgCalibrated(false);
    bool g_getFirstPoints = true;
    bool g_getBackZoom = false;
    float g_backgroundHeightMm = 0.0f;
    float g_firstCandidateHeightMm = 0.0f;
    bool g_firstYRotationSelected = true;
    Mat3f g_rotForward = Mat3f::Identity();
    Mat3f g_rotInverse = Mat3f::Identity();

    float g_backDistanceThresholdMm = 5.0f;
    int g_backMaxIterations = 1000;
    float g_heightFilterMm = 10.0f;
    int g_heightAlarmCount = 100;
    int g_voxelSizeMm = 2;
    float g_outlierRadiusMm = 15.0f;
    int g_outlierMinimumNeighbors = 30;
    float g_checkRoiLength = 0.8f;
    float g_checkRoiWidth = 0.8f;
    float g_filterHeightUpperMm = 30.0f;
    float g_filterHeightDownMm = 30.0f;
    float g_containerHeightMm = 300.0f;
    float g_containerLengthMm = 595.0f;
    float g_containerWidthMm = 390.0f;
    float g_fixLengthMm = 0.0f;
    float g_fixWidthMm = 0.0f;
    int g_alignedAndOrdered = 0;
    float g_topMarginLengthMm = 40.0f;
    float g_topMarginWidthMm = 20.0f;
    float g_bottomMarginLengthMm = 75.0f;
    float g_bottomMarginWidthMm = 55.0f;

    bool g_showBack = true;
    bool g_showSafe = true;
    bool g_getColor = false;
    bool g_getDepth = false;
    Point2i g_backLeftUp = { 100, 100 };
    Point2i g_safeLeftUp = { 100, 100 };
    int g_backImageWidth = 100;
    int g_backImageHeight = 100;
    int g_safeImageWidth = 100;
    int g_safeImageHeight = 100;

    std::vector<Point2i> g_depthBoxPoints;
    std::mutex g_depthBoxPointsMutex;
    std::vector<Point2i> g_rgbHighPoints;
    std::mutex g_rgbHighPointsMutex;

    App_Cb g_depthCallback = nullptr;
    App_Cb g_colorCallback = nullptr;
    AppEvent_Cb g_eventCallback = nullptr;
    AppPm_Cb g_measurementCallback = nullptr;
    AS_CAM_Parameter_s g_cameraParameters = {};

    std::queue<CloudTask> g_taskQueue;
    std::mutex g_queueMutex;
    std::condition_variable g_queueCondition;
    std::atomic<bool> g_workerRunning(false);
    std::thread g_workerThread;

    /** 向已注册的调用方发送事件；C ABI 边界不允许异常向外传播。 */
    void EmitEvent(int32_t id, const char* message) noexcept
    {
        try
        {
            if (g_eventCallback != nullptr)
            {
                g_eventCallback(id, message);
            }
        }
        catch (...)
        {
        }
    }

    /** 将点从深度相机坐标系旋转到 RGB 外参坐标系。 */
    Vec3f RotatePointToRgb(const Vec3f& point)
    {
        return {
            g_cameraParameters.R00 * point.x + g_cameraParameters.R01 * point.y
                + g_cameraParameters.R02 * point.z,
            g_cameraParameters.R10 * point.x + g_cameraParameters.R11 * point.y
                + g_cameraParameters.R12 * point.z,
            g_cameraParameters.R20 * point.x + g_cameraParameters.R21 * point.y
                + g_cameraParameters.R22 * point.z
        };
    }

    /** 使用 RGB 相机的外参、畸变和内参把毫米点投影为像素。 */
    Point2i convertCloudToRGB(double x, double y, double z)
    {
        const Vec3f rotated = RotatePointToRgb(
            { static_cast<float>(x), static_cast<float>(y), static_cast<float>(z) });
        const double translatedX = rotated.x + g_cameraParameters.T1;
        const double translatedY = rotated.y + g_cameraParameters.T2;
        const double translatedZ = rotated.z + g_cameraParameters.T3;
        if (translatedZ <= 1e-6)
        {
            return { -1, -1 };
        }

        const double normalizedX = translatedX / translatedZ;
        const double normalizedY = translatedY / translatedZ;
        const double radiusSquared = normalizedX * normalizedX + normalizedY * normalizedY;
        const double radial = 1.0 + g_cameraParameters.K1rgb * radiusSquared
            + g_cameraParameters.K2rgb * radiusSquared * radiusSquared
            + g_cameraParameters.K3rgb * radiusSquared * radiusSquared * radiusSquared;
        const double tangentialX = 2.0 * g_cameraParameters.P1rgb * normalizedX * normalizedY
            + g_cameraParameters.P2rgb * (radiusSquared + 2.0 * normalizedX * normalizedX);
        const double tangentialY = g_cameraParameters.P1rgb
            * (radiusSquared + 2.0 * normalizedY * normalizedY)
            + 2.0 * g_cameraParameters.P2rgb * normalizedX * normalizedY;
        const double distortedX = normalizedX * radial + tangentialX;
        const double distortedY = normalizedY * radial + tangentialY;
        return {
            static_cast<int>(std::round(g_cameraParameters.fxrgb * distortedX + g_cameraParameters.cxrgb)),
            static_cast<int>(std::round(g_cameraParameters.fyrgb * distortedY + g_cameraParameters.cyrgb))
        };
    }

    /** 使用深度相机的畸变和内参把毫米点投影为像素。 */
    Point2i convertCloudToDepth(double x, double y, double z)
    {
        if (z <= 1e-6)
        {
            return { -1, -1 };
        }

        const double normalizedX = x / z;
        const double normalizedY = y / z;
        const double radiusSquared = normalizedX * normalizedX + normalizedY * normalizedY;
        const double radial = 1.0 + g_cameraParameters.K1ir * radiusSquared
            + g_cameraParameters.K2ir * radiusSquared * radiusSquared
            + g_cameraParameters.K3ir * radiusSquared * radiusSquared * radiusSquared;
        const double tangentialX = 2.0 * g_cameraParameters.P1ir * normalizedX * normalizedY
            + g_cameraParameters.P2ir * (radiusSquared + 2.0 * normalizedX * normalizedX);
        const double tangentialY = g_cameraParameters.P1ir
            * (radiusSquared + 2.0 * normalizedY * normalizedY)
            + 2.0 * g_cameraParameters.P2ir * normalizedX * normalizedY;
        const double distortedX = normalizedX * radial + tangentialX;
        const double distortedY = normalizedY * radial + tangentialY;
        return {
            static_cast<int>(std::round(g_cameraParameters.fxir * distortedX + g_cameraParameters.cxir)),
            static_cast<int>(std::round(g_cameraParameters.fyir * distortedY + g_cameraParameters.cyir))
        };
    }

    /** 以二进制 little-endian PLY 保存紧密排列的 XYZ float 点。 */
    bool SaveBackgroundPly(const char* path, const std::vector<Vec3f>& points)
    {
        FILE* file = nullptr;
        if (fopen_s(&file, path, "wb") != 0 || file == nullptr)
        {
            return false;
        }

        const int headerResult = std::fprintf(
            file,
            "ply\nformat binary_little_endian 1.0\nelement vertex %zu\n"
            "property float x\nproperty float y\nproperty float z\nend_header\n",
            points.size());
        const size_t written = points.empty()
            ? 0
            : std::fwrite(points.data(), sizeof(Vec3f), points.size(), file);
        const bool succeeded = headerResult > 0 && (points.empty() || written == points.size())
            && std::fclose(file) == 0;
        return succeeded;
    }

    /** 读取本实现的二进制 PLY，也兼容旧部署生成的 ASCII XYZ PLY。 */
    bool LoadBackgroundPly(const char* path, std::vector<Vec3f>& points)
    {
        points.clear();
        FILE* file = nullptr;
        if (fopen_s(&file, path, "rb") != 0 || file == nullptr)
        {
            return false;
        }

        char line[512] = {};
        bool isBinary = false;
        bool isAscii = false;
        bool foundEndHeader = false;
        size_t vertexCount = 0;
        while (std::fgets(line, static_cast<int>(sizeof(line)), file) != nullptr)
        {
            if (std::strncmp(line, "format binary_little_endian 1.0", 31) == 0)
            {
                isBinary = true;
            }
            else if (std::strncmp(line, "format ascii 1.0", 16) == 0)
            {
                isAscii = true;
            }
            else if (std::strncmp(line, "element vertex ", 15) == 0)
            {
                unsigned long long parsedCount = 0;
                if (sscanf_s(line + 15, "%llu", &parsedCount) == 1)
                {
                    vertexCount = static_cast<size_t>(parsedCount);
                }
            }
            else if (std::strncmp(line, "end_header", 10) == 0)
            {
                foundEndHeader = true;
                break;
            }
        }

        if (!foundEndHeader || vertexCount == 0
            || vertexCount > points.max_size())
        {
            std::fclose(file);
            return false;
        }

        points.resize(vertexCount);
        bool succeeded = false;
        if (isBinary)
        {
            succeeded = std::fread(points.data(), sizeof(Vec3f), vertexCount, file) == vertexCount;
        }
        else if (isAscii)
        {
            succeeded = true;
            for (size_t index = 0; index < vertexCount; ++index)
            {
                if (std::fgets(line, static_cast<int>(sizeof(line)), file) == nullptr
                    || sscanf_s(line, "%f %f %f", &points[index].x, &points[index].y,
                        &points[index].z) != 3)
                {
                    succeeded = false;
                    break;
                }
            }
        }

        std::fclose(file);
        if (!succeeded)
        {
            points.clear();
        }
        return succeeded;
    }

    /** 用 Jacobi 迭代求三阶对称矩阵最小特征值对应的单位特征向量。 */
    Vec3f SmallestCovarianceAxis(double covariance[3][3])
    {
        double basis[3][3] = {
            { 1.0, 0.0, 0.0 },
            { 0.0, 1.0, 0.0 },
            { 0.0, 0.0, 1.0 }
        };
        for (int sweep = 0; sweep < 20; ++sweep)
        {
            int p = 0;
            int q = 1;
            double largest = std::fabs(covariance[0][1]);
            if (std::fabs(covariance[0][2]) > largest)
            {
                p = 0;
                q = 2;
                largest = std::fabs(covariance[0][2]);
            }
            if (std::fabs(covariance[1][2]) > largest)
            {
                p = 1;
                q = 2;
                largest = std::fabs(covariance[1][2]);
            }
            if (largest < 1e-12)
            {
                break;
            }

            const double angle = 0.5 * std::atan2(
                2.0 * covariance[p][q], covariance[q][q] - covariance[p][p]);
            const double cosine = std::cos(angle);
            const double sine = std::sin(angle);
            const double app = covariance[p][p];
            const double aqq = covariance[q][q];
            const double apq = covariance[p][q];
            covariance[p][p] = cosine * cosine * app - 2.0 * sine * cosine * apq
                + sine * sine * aqq;
            covariance[q][q] = sine * sine * app + 2.0 * sine * cosine * apq
                + cosine * cosine * aqq;
            covariance[p][q] = 0.0;
            covariance[q][p] = 0.0;
            for (int axis = 0; axis < 3; ++axis)
            {
                if (axis != p && axis != q)
                {
                    const double aip = covariance[axis][p];
                    const double aiq = covariance[axis][q];
                    covariance[axis][p] = cosine * aip - sine * aiq;
                    covariance[p][axis] = covariance[axis][p];
                    covariance[axis][q] = sine * aip + cosine * aiq;
                    covariance[q][axis] = covariance[axis][q];
                }
                const double vip = basis[axis][p];
                const double viq = basis[axis][q];
                basis[axis][p] = cosine * vip - sine * viq;
                basis[axis][q] = sine * vip + cosine * viq;
            }
        }

        int smallestIndex = 0;
        if (covariance[1][1] < covariance[smallestIndex][smallestIndex])
        {
            smallestIndex = 1;
        }
        if (covariance[2][2] < covariance[smallestIndex][smallestIndex])
        {
            smallestIndex = 2;
        }
        Vec3f normal = {
            static_cast<float>(basis[0][smallestIndex]),
            static_cast<float>(basis[1][smallestIndex]),
            static_cast<float>(basis[2][smallestIndex])
        };
        const float length = std::sqrt(normal.x * normal.x + normal.y * normal.y + normal.z * normal.z);
        if (length > 1e-12f)
        {
            normal.x /= length;
            normal.y /= length;
            normal.z /= length;
        }
        if (normal.z < 0.0f)
        {
            normal.x = -normal.x;
            normal.y = -normal.y;
            normal.z = -normal.z;
        }
        return normal;
    }

    /** 以确定性 RANSAC 找平面，再用全部内点的协方差最小特征向量精修。 */
    bool FitPlaneRansac(
        const std::vector<Vec3f>& points,
        float distanceThresholdMm,
        int maxIterations,
        PlaneFit& fit)
    {
        if (points.size() < 3 || !(distanceThresholdMm > 0.0f))
        {
            return false;
        }

        const size_t stride = std::max<size_t>(1, points.size() / kMaximumRansacSampleCount);
        std::vector<size_t> sampleIndices;
        sampleIndices.reserve(std::min(points.size(), kMaximumRansacSampleCount));
        for (size_t index = 0; index < points.size()
            && sampleIndices.size() < kMaximumRansacSampleCount; index += stride)
        {
            sampleIndices.push_back(index);
        }
        if (sampleIndices.size() < 3)
        {
            return false;
        }

        std::mt19937 randomEngine(42);
        std::uniform_int_distribution<size_t> sampleDistribution(0, sampleIndices.size() - 1);
        size_t bestInlierCount = 0;
        PlaneFit bestFit = {};
        const int iterationCount = std::max(1, std::min(maxIterations, 500));
        for (int iteration = 0; iteration < iterationCount; ++iteration)
        {
            const size_t first = sampleDistribution(randomEngine);
            size_t second = sampleDistribution(randomEngine);
            size_t third = sampleDistribution(randomEngine);
            if (second == first || third == first || third == second)
            {
                continue;
            }

            const Vec3f& p0 = points[sampleIndices[first]];
            const Vec3f& p1 = points[sampleIndices[second]];
            const Vec3f& p2 = points[sampleIndices[third]];
            const float ux = p1.x - p0.x;
            const float uy = p1.y - p0.y;
            const float uz = p1.z - p0.z;
            const float vx = p2.x - p0.x;
            const float vy = p2.y - p0.y;
            const float vz = p2.z - p0.z;
            float a = uy * vz - uz * vy;
            float b = uz * vx - ux * vz;
            float c = ux * vy - uy * vx;
            const float normalLength = std::sqrt(a * a + b * b + c * c);
            if (normalLength < 1e-6f)
            {
                continue;
            }
            a /= normalLength;
            b /= normalLength;
            c /= normalLength;
            const float d = -(a * p0.x + b * p0.y + c * p0.z);

            size_t inlierCount = 0;
            for (size_t sampleIndex : sampleIndices)
            {
                const Vec3f& point = points[sampleIndex];
                if (std::fabs(a * point.x + b * point.y + c * point.z + d)
                    <= distanceThresholdMm)
                {
                    ++inlierCount;
                }
            }
            if (inlierCount > bestInlierCount)
            {
                bestInlierCount = inlierCount;
                bestFit = { a, b, c, d, inlierCount };
                if (static_cast<double>(inlierCount) / sampleIndices.size() > 0.85)
                {
                    break;
                }
            }
        }
        if (bestInlierCount < 3)
        {
            return false;
        }

        double centerX = 0.0;
        double centerY = 0.0;
        double centerZ = 0.0;
        size_t allInlierCount = 0;
        for (const Vec3f& point : points)
        {
            if (std::fabs(bestFit.a * point.x + bestFit.b * point.y
                + bestFit.c * point.z + bestFit.d) <= distanceThresholdMm)
            {
                centerX += point.x;
                centerY += point.y;
                centerZ += point.z;
                ++allInlierCount;
            }
        }
        if (allInlierCount < 3)
        {
            return false;
        }
        centerX /= allInlierCount;
        centerY /= allInlierCount;
        centerZ /= allInlierCount;

        double covariance[3][3] = {};
        for (const Vec3f& point : points)
        {
            if (std::fabs(bestFit.a * point.x + bestFit.b * point.y
                + bestFit.c * point.z + bestFit.d) > distanceThresholdMm)
            {
                continue;
            }
            const double x = point.x - centerX;
            const double y = point.y - centerY;
            const double z = point.z - centerZ;
            covariance[0][0] += x * x;
            covariance[0][1] += x * y;
            covariance[0][2] += x * z;
            covariance[1][1] += y * y;
            covariance[1][2] += y * z;
            covariance[2][2] += z * z;
        }
        covariance[1][0] = covariance[0][1];
        covariance[2][0] = covariance[0][2];
        covariance[2][1] = covariance[1][2];

        const Vec3f normal = SmallestCovarianceAxis(covariance);
        if (!std::isfinite(normal.x) || !std::isfinite(normal.y) || !std::isfinite(normal.z))
        {
            return false;
        }
        fit = {
            normal.x,
            normal.y,
            normal.z,
            static_cast<float>(-(normal.x * centerX + normal.y * centerY + normal.z * centerZ)),
            allInlierCount
        };
        return std::isfinite(fit.d);
    }

    /** 将整个点集旋转到给定坐标系，目标向量复用容量。 */
    void TransformPoints(
        const std::vector<Vec3f>& source,
        const Mat3f& rotation,
        std::vector<Vec3f>& destination)
    {
        destination.resize(source.size());
        for (size_t index = 0; index < source.size(); ++index)
        {
            destination[index] = rotation.MulVec(source[index]);
        }
    }

    /** 校验平面高度，避免错误标定污染已提交的旋转状态。 */
    bool TryGetPlaneHeight(const PlaneFit& plane, float& heightMm)
    {
        if (!std::isfinite(plane.c) || !std::isfinite(plane.d) || std::fabs(plane.c) < 1e-6f)
        {
            return false;
        }
        heightMm = std::fabs(plane.d / plane.c);
        return std::isfinite(heightMm) && heightMm > kMinimumValidDepthMm && heightMm < 10000.0f;
    }

    /** 按原 X/Y/X 候选顺序完成背景平面标定，并一次性提交正逆旋转。 */
    bool CalibrateBackgroundPlane(const float* rawData, int width, int height)
    {
        try
        {
            if (rawData == nullptr || width <= 0 || height <= 0)
            {
                return false;
            }

            const size_t expectedPointCount = static_cast<size_t>(width) * static_cast<size_t>(height);
            std::vector<Vec3f> backgroundPoints;
            if (!LoadBackgroundPly("background.ply", backgroundPoints)
                || backgroundPoints.size() < expectedPointCount)
            {
                backgroundPoints.resize(expectedPointCount);
                for (size_t index = 0; index < expectedPointCount; ++index)
                {
                    const float* source = rawData + index * 3;
                    backgroundPoints[index] = { source[0], source[1], source[2] };
                }
            }

            const int startX = std::max(0, std::min(width, g_backLeftUp.x));
            const int startY = std::max(0, std::min(height, g_backLeftUp.y));
            const int endX = static_cast<int>(std::max<int64_t>(0, std::min<int64_t>(
                width, static_cast<int64_t>(g_backLeftUp.x) + std::max(0, g_backImageWidth))));
            const int endY = static_cast<int>(std::max<int64_t>(0, std::min<int64_t>(
                height, static_cast<int64_t>(g_backLeftUp.y) + std::max(0, g_backImageHeight))));
            std::vector<Vec3f> roiPoints;
            roiPoints.reserve(static_cast<size_t>(std::max(0, endX - startX))
                * static_cast<size_t>(std::max(0, endY - startY)));
            for (int y = startY; y < endY; ++y)
            {
                for (int x = startX; x < endX; ++x)
                {
                    const Vec3f point = backgroundPoints[static_cast<size_t>(y) * width + x];
                    if (std::isfinite(point.x) && std::isfinite(point.y)
                        && std::isfinite(point.z) && point.z > kMinimumValidDepthMm)
                    {
                        roiPoints.push_back(point);
                    }
                }
            }
            if (roiPoints.size() < 10)
            {
                EmitEvent(400, "FAILED_TO_OBTAIN_THE_PLANE");
                return false;
            }

            PlaneFit firstPlane = {};
            if (!FitPlaneRansac(
                roiPoints, g_backDistanceThresholdMm, g_backMaxIterations, firstPlane))
            {
                EmitEvent(400, "FAILED_TO_OBTAIN_THE_PLANE");
                return false;
            }
            float firstHeightMm = 0.0f;
            if (!TryGetPlaneHeight(firstPlane, firstHeightMm))
            {
                EmitEvent(400, "FAILED_TO_OBTAIN_THE_PLANE");
                return false;
            }
            char eventBuffer[64] = {};
            snprintf(eventBuffer, sizeof(eventBuffer), "%.2f", firstHeightMm);
            EmitEvent(201, eventBuffer);

            const float firstNormalLength = std::sqrt(
                firstPlane.a * firstPlane.a + firstPlane.b * firstPlane.b
                + firstPlane.c * firstPlane.c);
            if (!(firstNormalLength > 1e-6f))
            {
                EmitEvent(400, "FAILED_TO_OBTAIN_THE_PLANE");
                return false;
            }
            const float cosX = std::sqrt(
                firstPlane.a * firstPlane.a + firstPlane.c * firstPlane.c) / firstNormalLength;
            const float sinX = firstPlane.b / firstNormalLength;
            Mat3f localBeginX = Mat3f::Identity();
            localBeginX.m[4] = cosX;
            localBeginX.m[5] = -sinX;
            localBeginX.m[7] = sinX;
            localBeginX.m[8] = cosX;

            std::vector<Vec3f> afterX;
            TransformPoints(roiPoints, localBeginX, afterX);
            PlaneFit secondPlane = {};
            if (!FitPlaneRansac(
                afterX, g_backDistanceThresholdMm, g_backMaxIterations, secondPlane))
            {
                EmitEvent(400, "FAILED_TO_OBTAIN_THE_PLANE");
                return false;
            }
            float secondHeightMm = 0.0f;
            if (!TryGetPlaneHeight(secondPlane, secondHeightMm))
            {
                EmitEvent(400, "FAILED_TO_OBTAIN_THE_PLANE");
                return false;
            }
            snprintf(eventBuffer, sizeof(eventBuffer), "%.2f", secondHeightMm);
            EmitEvent(202, eventBuffer);

            const float secondNormalLength = std::sqrt(
                secondPlane.a * secondPlane.a + secondPlane.b * secondPlane.b
                + secondPlane.c * secondPlane.c);
            if (!(secondNormalLength > 1e-6f))
            {
                EmitEvent(400, "FAILED_TO_OBTAIN_THE_PLANE");
                return false;
            }
            const float cosY = secondPlane.c / secondNormalLength;
            const float sinY = std::sqrt(
                secondPlane.a * secondPlane.a + secondPlane.b * secondPlane.b)
                / secondNormalLength;
            Mat3f localBeginY = Mat3f::Identity();
            localBeginY.m[0] = cosY;
            localBeginY.m[2] = sinY;
            localBeginY.m[6] = -sinY;
            localBeginY.m[8] = cosY;
            Mat3f localEndY = Mat3f::Identity();
            localEndY.m[0] = cosY;
            localEndY.m[2] = -sinY;
            localEndY.m[6] = sinY;
            localEndY.m[8] = cosY;

            std::vector<Vec3f> candidatePoints;
            TransformPoints(afterX, localBeginY, candidatePoints);
            PlaneFit candidatePlane = {};
            if (!FitPlaneRansac(
                candidatePoints, g_backDistanceThresholdMm, g_backMaxIterations, candidatePlane))
            {
                EmitEvent(400, "FAILED_TO_OBTAIN_THE_PLANE");
                return false;
            }
            float candidateHeightMm = 0.0f;
            if (!TryGetPlaneHeight(candidatePlane, candidateHeightMm))
            {
                EmitEvent(400, "FAILED_TO_OBTAIN_THE_PLANE");
                return false;
            }
            snprintf(eventBuffer, sizeof(eventBuffer), "%.2f", candidateHeightMm);
            EmitEvent(203, eventBuffer);

            Mat3f finalY = localBeginY;
            float finalHeightMm = candidateHeightMm;
            bool firstYRotationSelected = true;
            if (candidateHeightMm > secondHeightMm)
            {
                TransformPoints(afterX, localEndY, candidatePoints);
                if (!FitPlaneRansac(
                    candidatePoints, g_backDistanceThresholdMm, g_backMaxIterations, candidatePlane)
                    || !TryGetPlaneHeight(candidatePlane, finalHeightMm))
                {
                    EmitEvent(400, "FAILED_TO_OBTAIN_THE_PLANE");
                    return false;
                }
                snprintf(eventBuffer, sizeof(eventBuffer), "%.2f", finalHeightMm);
                EmitEvent(204, eventBuffer);
                finalY = localEndY;
                firstYRotationSelected = false;
            }

            // 所有拟合均成功后才发布新标定，测量线程不会看到半更新状态。
            const Mat3f forward = Mat3f::Mul(finalY, localBeginX);
            g_rotForward = forward;
            g_rotInverse = forward.Transpose();
            g_backgroundHeightMm = finalHeightMm;
            g_firstCandidateHeightMm = candidateHeightMm;
            g_firstYRotationSelected = firstYRotationSelected;
            g_bgCalibrated.store(true, std::memory_order_release);
            SaveBackgroundPly("background.ply", backgroundPoints);
            return true;
        }
        catch (...)
        {
            EmitEvent(400, "FAILED_TO_OBTAIN_THE_PLANE");
            return false;
        }
    }

    /** 计算二维叉积，正值表示 origin->first->second 为逆时针。 */
    float Cross(const Point2f& origin, const Point2f& first, const Point2f& second)
    {
        return (first.x - origin.x) * (second.y - origin.y)
            - (first.y - origin.y) * (second.x - origin.x);
    }

    /** 用 Andrew 单调链计算去重后的二维凸包，结果按逆时针排列。 */
    bool BuildConvexHull(std::vector<Point2f>& points, std::vector<Point2f>& hull)
    {
        hull.clear();
        if (points.size() < 3)
        {
            return false;
        }
        std::sort(points.begin(), points.end(), [](const Point2f& left, const Point2f& right)
        {
            return left.x < right.x || (left.x == right.x && left.y < right.y);
        });
        points.erase(std::unique(points.begin(), points.end(), [](const Point2f& left, const Point2f& right)
        {
            return left.x == right.x && left.y == right.y;
        }), points.end());
        if (points.size() < 3)
        {
            return false;
        }

        hull.resize(points.size() * 2);
        size_t count = 0;
        for (const Point2f& point : points)
        {
            while (count >= 2 && Cross(hull[count - 2], hull[count - 1], point) <= 0.0f)
            {
                --count;
            }
            hull[count++] = point;
        }
        const size_t lowerCount = count;
        for (size_t index = points.size() - 1; index > 0; --index)
        {
            const Point2f& point = points[index - 1];
            while (count > lowerCount && Cross(hull[count - 2], hull[count - 1], point) <= 0.0f)
            {
                --count;
            }
            hull[count++] = point;
        }
        if (count > 1)
        {
            --count;
        }
        hull.resize(count);
        return hull.size() >= 3;
    }

    /** 对凸包每条边投影，取得最小面积旋转矩形。 */
    bool FindMinimumAreaRect(const std::vector<Point2f>& hull, BoundingRect2f& rectangle)
    {
        if (hull.size() < 3)
        {
            return false;
        }

        double bestArea = std::numeric_limits<double>::infinity();
        for (size_t index = 0; index < hull.size(); ++index)
        {
            const Point2f& first = hull[index];
            const Point2f& second = hull[(index + 1) % hull.size()];
            const float edgeX = second.x - first.x;
            const float edgeY = second.y - first.y;
            const float edgeLength = std::sqrt(edgeX * edgeX + edgeY * edgeY);
            if (edgeLength <= 1e-6f)
            {
                continue;
            }
            const Point2f uAxis = { edgeX / edgeLength, edgeY / edgeLength };
            const Point2f vAxis = { -uAxis.y, uAxis.x };
            float minU = std::numeric_limits<float>::infinity();
            float maxU = -std::numeric_limits<float>::infinity();
            float minV = std::numeric_limits<float>::infinity();
            float maxV = -std::numeric_limits<float>::infinity();
            for (const Point2f& point : hull)
            {
                const float u = point.x * uAxis.x + point.y * uAxis.y;
                const float v = point.x * vAxis.x + point.y * vAxis.y;
                minU = std::min(minU, u);
                maxU = std::max(maxU, u);
                minV = std::min(minV, v);
                maxV = std::max(maxV, v);
            }
            const float width = maxU - minU;
            const float height = maxV - minV;
            const double area = static_cast<double>(width) * height;
            if (area < bestArea)
            {
                bestArea = area;
                const float centerU = 0.5f * (minU + maxU);
                const float centerV = 0.5f * (minV + maxV);
                rectangle = {
                    { centerU * uAxis.x + centerV * vAxis.x,
                      centerU * uAxis.y + centerV * vAxis.y },
                    uAxis,
                    vAxis,
                    width,
                    height
                };
            }
        }
        return std::isfinite(bestArea) && rectangle.width > 0.0f && rectangle.height > 0.0f;
    }

    /** 清除上一帧的箱框和超高点，防止失败帧继续显示旧结果。 */
    void ClearMeasurementOverlays()
    {
        {
            std::lock_guard<std::mutex> lock(g_depthBoxPointsMutex);
            g_depthBoxPoints.clear();
        }
        {
            std::lock_guard<std::mutex> lock(g_rgbHighPointsMutex);
            g_rgbHighPoints.clear();
        }
    }

    /**
     * 在单工作线程上执行扁平网格量方。
     * 返回值由调用方在同步调用测量回调后释放；失败返回 nullptr 并清除覆盖层。
     */
    ContainerInfo* CalBackPoints(
        const float* rawData,
        size_t pointCount,
        int imageWidth,
        int imageHeight)
    {
        static std::vector<Vec3f> s_leveled;
        static std::vector<uint32_t> s_cellGeneration;
        static std::vector<uint32_t> s_rimGeneration;
        static std::vector<uint32_t> s_upperGeneration;
        static std::vector<uint32_t> s_upperInsideGeneration;
        static std::vector<Vec3f> s_cellPoint;
        static std::vector<int> s_occupiedCells;
        static std::vector<int> s_rimCells;
        static std::vector<int> s_insideCells;
        static std::vector<int> s_upperCells;
        static std::vector<int> s_upperInsideCells;
        static std::vector<int> s_upperCleanCells;
        static std::vector<Point2f> s_hullInput;
        static std::vector<Point2f> s_hull;
        static uint32_t s_generationCounter = 0;

        if (rawData == nullptr || imageWidth <= 0 || imageHeight <= 0)
        {
            return nullptr;
        }
        const size_t imagePointCount = static_cast<size_t>(imageWidth) * imageHeight;
        if (pointCount < imagePointCount)
        {
            return nullptr;
        }
        const auto startTime = std::chrono::steady_clock::now();

        const int safeStartX = std::max(0, std::min(imageWidth, g_safeLeftUp.x));
        const int safeStartY = std::max(0, std::min(imageHeight, g_safeLeftUp.y));
        const int safeEndX = static_cast<int>(std::max<int64_t>(0, std::min<int64_t>(
            imageWidth, static_cast<int64_t>(g_safeLeftUp.x) + std::max(0, g_safeImageWidth))));
        const int safeEndY = static_cast<int>(std::max<int64_t>(0, std::min<int64_t>(
            imageHeight, static_cast<int64_t>(g_safeLeftUp.y) + std::max(0, g_safeImageHeight))));
        s_leveled.clear();
        const size_t roiCapacity = static_cast<size_t>(std::max(0, safeEndX - safeStartX))
            * static_cast<size_t>(std::max(0, safeEndY - safeStartY));
        if (s_leveled.capacity() < roiCapacity)
        {
            s_leveled.reserve(roiCapacity);
        }

        float minX = std::numeric_limits<float>::infinity();
        float maxX = -std::numeric_limits<float>::infinity();
        float minY = std::numeric_limits<float>::infinity();
        float maxY = -std::numeric_limits<float>::infinity();
        const float* rotation = g_rotForward.m;
        for (int y = safeStartY; y < safeEndY; ++y)
        {
            const float* source = rawData
                + (static_cast<size_t>(y) * imageWidth + safeStartX) * 3;
            for (int x = safeStartX; x < safeEndX; ++x, source += 3)
            {
                const float rawX = source[0];
                const float rawY = source[1];
                const float rawZ = source[2];
                if (!std::isfinite(rawX) || !std::isfinite(rawY) || !std::isfinite(rawZ)
                    || rawZ <= kMinimumValidDepthMm)
                {
                    continue;
                }
                const Vec3f point = {
                    rotation[0] * rawX + rotation[1] * rawY + rotation[2] * rawZ,
                    rotation[3] * rawX + rotation[4] * rawY + rotation[5] * rawZ,
                    rotation[6] * rawX + rotation[7] * rawY + rotation[8] * rawZ
                };
                if (std::fabs(point.x) > kMaximumCoordinateMm
                    || std::fabs(point.y) > kMaximumCoordinateMm
                    || point.z < kMinimumValidDepthMm
                    || point.z > g_backgroundHeightMm + 200.0f)
                {
                    continue;
                }
                s_leveled.push_back(point);
                minX = std::min(minX, point.x);
                maxX = std::max(maxX, point.x);
                minY = std::min(minY, point.y);
                maxY = std::max(maxY, point.y);
            }
        }
        if (s_leveled.empty())
        {
            ClearMeasurementOverlays();
            EmitEvent(400, "CANTAINER_EMPTY");
            return nullptr;
        }

        const float leafSizeMm = g_voxelSizeMm > 0 ? static_cast<float>(g_voxelSizeMm) : 1.0f;
        const float inverseLeaf = 1.0f / leafSizeMm;
        const int minIndexX = static_cast<int>(std::floor(minX * inverseLeaf));
        const int maxIndexX = static_cast<int>(std::floor(maxX * inverseLeaf));
        const int minIndexY = static_cast<int>(std::floor(minY * inverseLeaf));
        const int maxIndexY = static_cast<int>(std::floor(maxY * inverseLeaf));
        const int gridWidth = maxIndexX - minIndexX + 1;
        const int gridHeight = maxIndexY - minIndexY + 1;
        const int64_t gridCellCount64 = static_cast<int64_t>(gridWidth) * gridHeight;
        if (gridWidth <= 0 || gridHeight <= 0 || gridCellCount64 > kMaximumGridCellCount)
        {
            ClearMeasurementOverlays();
            return nullptr;
        }
        const size_t gridCellCount = static_cast<size_t>(gridCellCount64);

        uint32_t generation = ++s_generationCounter;
        if (generation == 0)
        {
            std::fill(s_cellGeneration.begin(), s_cellGeneration.end(), 0);
            std::fill(s_rimGeneration.begin(), s_rimGeneration.end(), 0);
            std::fill(s_upperGeneration.begin(), s_upperGeneration.end(), 0);
            std::fill(s_upperInsideGeneration.begin(), s_upperInsideGeneration.end(), 0);
            generation = 1;
            s_generationCounter = generation;
        }
        if (s_cellGeneration.size() < gridCellCount)
        {
            s_cellGeneration.resize(gridCellCount, 0);
            s_rimGeneration.resize(gridCellCount, 0);
            s_upperGeneration.resize(gridCellCount, 0);
            s_upperInsideGeneration.resize(gridCellCount, 0);
            s_cellPoint.resize(gridCellCount);
        }
        s_occupiedCells.clear();
        s_rimCells.clear();
        s_insideCells.clear();
        s_upperCells.clear();
        s_upperInsideCells.clear();
        s_upperCleanCells.clear();
        s_hullInput.clear();
        s_hull.clear();

        for (const Vec3f& point : s_leveled)
        {
            const int cellX = static_cast<int>(std::floor(point.x * inverseLeaf)) - minIndexX;
            const int cellY = static_cast<int>(std::floor(point.y * inverseLeaf)) - minIndexY;
            const int cellIndex = cellY * gridWidth + cellX;
            if (s_cellGeneration[cellIndex] != generation)
            {
                s_cellGeneration[cellIndex] = generation;
                s_cellPoint[cellIndex] = point;
                s_occupiedCells.push_back(cellIndex);
            }
            else if (point.z > s_cellPoint[cellIndex].z)
            {
                s_cellPoint[cellIndex] = point;
            }
        }

        const float topZ = g_backgroundHeightMm - g_containerHeightMm;
        const float rimMinimumZ = topZ - g_filterHeightUpperMm;
        const float rimMaximumZ = topZ + g_filterHeightDownMm;
        const float upperZLimit = topZ - g_heightFilterMm;
        for (int cellIndex : s_occupiedCells)
        {
            const Vec3f& point = s_cellPoint[cellIndex];
            if (point.z >= rimMinimumZ && point.z <= rimMaximumZ)
            {
                s_rimGeneration[cellIndex] = generation;
                s_rimCells.push_back(cellIndex);
            }
            if (point.z >= rimMinimumZ && point.z <= g_backgroundHeightMm)
            {
                s_insideCells.push_back(cellIndex);
            }
            if (upperZLimit > kMinimumValidDepthMm
                && point.z >= kMinimumValidDepthMm && point.z <= upperZLimit)
            {
                s_upperGeneration[cellIndex] = generation;
                s_upperCells.push_back(cellIndex);
            }
        }
        if (s_rimCells.size() <= 1000)
        {
            ClearMeasurementOverlays();
            EmitEvent(400, "NO_CANTAINER");
            return nullptr;
        }

        const float radiusMm = g_outlierRadiusMm;
        const float radiusSquared = radiusMm * radiusMm;
        const int minimumNeighbors = g_outlierMinimumNeighbors;
        const int radiusCells = radiusMm > 0.0f
            ? static_cast<int>(std::ceil(radiusMm * inverseLeaf))
            : 0;
        s_hullInput.reserve(std::max(s_hullInput.capacity(), s_rimCells.size()));
        for (int cellIndex : s_rimCells)
        {
            bool keep = radiusMm <= 0.0f || minimumNeighbors <= 0;
            if (!keep)
            {
                const int cellY = cellIndex / gridWidth;
                const int cellX = cellIndex - cellY * gridWidth;
                const int startY = std::max(0, cellY - radiusCells);
                const int endY = std::min(gridHeight - 1, cellY + radiusCells);
                const int startX = std::max(0, cellX - radiusCells);
                const int endX = std::min(gridWidth - 1, cellX + radiusCells);
                const Vec3f& point = s_cellPoint[cellIndex];
                int neighborCount = 0;
                for (int y = startY; y <= endY && neighborCount < minimumNeighbors; ++y)
                {
                    for (int x = startX; x <= endX; ++x)
                    {
                        const int neighborIndex = y * gridWidth + x;
                        if (neighborIndex == cellIndex
                            || s_rimGeneration[neighborIndex] != generation)
                        {
                            continue;
                        }
                        const Vec3f& neighbor = s_cellPoint[neighborIndex];
                        const float dx = point.x - neighbor.x;
                        const float dy = point.y - neighbor.y;
                        const float dz = point.z - neighbor.z;
                        if (dx * dx + dy * dy + dz * dz <= radiusSquared)
                        {
                            ++neighborCount;
                            if (neighborCount >= minimumNeighbors)
                            {
                                break;
                            }
                        }
                    }
                }
                keep = neighborCount >= minimumNeighbors;
            }
            if (keep)
            {
                const Vec3f& point = s_cellPoint[cellIndex];
                s_hullInput.push_back({ point.x, point.y });
            }
        }

        BoundingRect2f outerRectangle = {};
        if (!BuildConvexHull(s_hullInput, s_hull)
            || !FindMinimumAreaRect(s_hull, outerRectangle))
        {
            ClearMeasurementOverlays();
            EmitEvent(400, "CANTAINER_EMPTY");
            return nullptr;
        }

        const float effectiveTopLengthMargin = std::max(0.0f, g_topMarginLengthMm);
        const float effectiveTopWidthMargin = std::max(0.0f, g_topMarginWidthMm);
        const float effectiveBottomLengthMargin = std::max(0.0f, g_bottomMarginLengthMm);
        const float effectiveBottomWidthMargin = std::max(0.0f, g_bottomMarginWidthMm);
        const bool widthIsLongAxis = outerRectangle.width >= outerRectangle.height;
        const float topWidthTrim = widthIsLongAxis
            ? effectiveTopLengthMargin : effectiveTopWidthMargin;
        const float topHeightTrim = widthIsLongAxis
            ? effectiveTopWidthMargin : effectiveTopLengthMargin;
        const float bottomWidthTrim = widthIsLongAxis
            ? effectiveBottomLengthMargin : effectiveBottomWidthMargin;
        const float bottomHeightTrim = widthIsLongAxis
            ? effectiveBottomWidthMargin : effectiveBottomLengthMargin;
        const float topWidthMm = std::max(10.0f, outerRectangle.width - 2.0f * topWidthTrim);
        const float topHeightMm = std::max(10.0f, outerRectangle.height - 2.0f * topHeightTrim);
        const float bottomWidthMm = std::max(10.0f, outerRectangle.width - 2.0f * bottomWidthTrim);
        const float bottomHeightMm = std::max(10.0f, outerRectangle.height - 2.0f * bottomHeightTrim);

        if (g_getBackZoom)
        {
            g_getBackZoom = false;
            if (outerRectangle.width > outerRectangle.height)
            {
                g_fixLengthMm = outerRectangle.width - g_containerLengthMm;
                g_fixWidthMm = outerRectangle.height - g_containerWidthMm;
            }
            else
            {
                g_fixLengthMm = outerRectangle.height - g_containerLengthMm;
                g_fixWidthMm = outerRectangle.width - g_containerWidthMm;
            }
            char correctionBuffer[32] = {};
            snprintf(correctionBuffer, sizeof(correctionBuffer), "%.2f,%.2f",
                g_fixLengthMm, g_fixWidthMm);
            EmitEvent(5000, correctionBuffer);
        }

        const Point2f& uAxis = outerRectangle.uAxis;
        const Point2f& vAxis = outerRectangle.vAxis;
        const float halfTopWidthMm = 0.5f * topWidthMm;
        const float halfTopHeightMm = 0.5f * topHeightMm;
        for (int cellIndex : s_upperCells)
        {
            const Vec3f& point = s_cellPoint[cellIndex];
            const float dx = point.x - outerRectangle.center.x;
            const float dy = point.y - outerRectangle.center.y;
            const float u = dx * uAxis.x + dy * uAxis.y;
            const float v = dx * vAxis.x + dy * vAxis.y;
            if (std::fabs(u) <= halfTopWidthMm && std::fabs(v) <= halfTopHeightMm)
            {
                s_upperInsideGeneration[cellIndex] = generation;
                s_upperInsideCells.push_back(cellIndex);
            }
        }

        for (int cellIndex : s_upperInsideCells)
        {
            bool keep = radiusMm <= 0.0f || minimumNeighbors <= 0;
            if (!keep)
            {
                const int cellY = cellIndex / gridWidth;
                const int cellX = cellIndex - cellY * gridWidth;
                const int startY = std::max(0, cellY - radiusCells);
                const int endY = std::min(gridHeight - 1, cellY + radiusCells);
                const int startX = std::max(0, cellX - radiusCells);
                const int endX = std::min(gridWidth - 1, cellX + radiusCells);
                const Vec3f& point = s_cellPoint[cellIndex];
                int neighborCount = 0;
                for (int y = startY; y <= endY && neighborCount < minimumNeighbors; ++y)
                {
                    for (int x = startX; x <= endX; ++x)
                    {
                        const int neighborIndex = y * gridWidth + x;
                        if (neighborIndex == cellIndex
                            || s_upperInsideGeneration[neighborIndex] != generation)
                        {
                            continue;
                        }
                        const Vec3f& neighbor = s_cellPoint[neighborIndex];
                        const float dx = point.x - neighbor.x;
                        const float dy = point.y - neighbor.y;
                        const float dz = point.z - neighbor.z;
                        if (dx * dx + dy * dy + dz * dz <= radiusSquared)
                        {
                            ++neighborCount;
                            if (neighborCount >= minimumNeighbors)
                            {
                                break;
                            }
                        }
                    }
                }
                keep = neighborCount >= minimumNeighbors;
            }
            if (keep)
            {
                s_upperCleanCells.push_back(cellIndex);
            }
        }

        double accumulatedHeightMm = 0.0;
        int heightAddCount = 0;
        for (int cellIndex : s_insideCells)
        {
            const Vec3f& point = s_cellPoint[cellIndex];
            const float dx = point.x - outerRectangle.center.x;
            const float dy = point.y - outerRectangle.center.y;
            const float u = dx * uAxis.x + dy * uAxis.y;
            const float v = dx * vAxis.x + dy * vAxis.y;
            float interpolation = g_containerHeightMm > 1e-3f
                ? (point.z - topZ) / g_containerHeightMm
                : 0.0f;
            interpolation = std::max(0.0f, std::min(interpolation, 1.0f));
            const float halfWidth = 0.5f
                * (topWidthMm + interpolation * (bottomWidthMm - topWidthMm));
            const float halfHeight = 0.5f
                * (topHeightMm + interpolation * (bottomHeightMm - topHeightMm));
            if (std::fabs(u) <= halfWidth && std::fabs(v) <= halfHeight)
            {
                const float measuredHeightMm = g_backgroundHeightMm - point.z;
                if (measuredHeightMm > g_heightFilterMm)
                {
                    ++heightAddCount;
                    accumulatedHeightMm += std::min(measuredHeightMm, g_containerHeightMm);
                }
            }
        }

        ContainerInfo* containerInfo = new (std::nothrow) ContainerInfo();
        if (containerInfo == nullptr)
        {
            ClearMeasurementOverlays();
            return nullptr;
        }
        if (outerRectangle.width > outerRectangle.height)
        {
            containerInfo->length = outerRectangle.width - g_fixLengthMm;
            containerInfo->width = outerRectangle.height - g_fixWidthMm;
        }
        else
        {
            containerInfo->length = outerRectangle.width - g_fixWidthMm;
            containerInfo->width = outerRectangle.height - g_fixLengthMm;
        }

        // 棱台体积 V = H / 3 * (A_top + A_bottom + sqrt(A_top * A_bottom))。
        const double nominalTopLengthMm = std::max(
            10.0, static_cast<double>(g_containerLengthMm) - 2.0 * effectiveTopLengthMargin);
        const double nominalTopWidthMm = std::max(
            10.0, static_cast<double>(g_containerWidthMm) - 2.0 * effectiveTopWidthMargin);
        const double nominalBottomLengthMm = std::max(
            10.0, static_cast<double>(g_containerLengthMm) - 2.0 * effectiveBottomLengthMargin);
        const double nominalBottomWidthMm = std::max(
            10.0, static_cast<double>(g_containerWidthMm) - 2.0 * effectiveBottomWidthMargin);
        const double topAreaMm2 = nominalTopLengthMm * nominalTopWidthMm;
        const double bottomAreaMm2 = nominalBottomLengthMm * nominalBottomWidthMm;
        const double fullHeightSum = (static_cast<double>(g_containerHeightMm) / 3.0)
            * (topAreaMm2 + bottomAreaMm2 + std::sqrt(topAreaMm2 * bottomAreaMm2))
            / (static_cast<double>(leafSizeMm) * leafSizeMm);
        float occupiedPercent = 0.0f;
        if (fullHeightSum > 1e-6)
        {
            occupiedPercent = static_cast<float>(accumulatedHeightMm / fullHeightSum * 100.0);
            occupiedPercent = std::max(0.0f, std::min(occupiedPercent, 100.0f));
        }
        containerInfo->volume = occupiedPercent;
        containerInfo->height = g_containerHeightMm;
        containerInfo->centerDepthX = static_cast<int32_t>(g_cameraParameters.cxir);
        containerInfo->centerDepthY = static_cast<int32_t>(g_cameraParameters.cyir);
        containerInfo->centerRGBX = static_cast<int32_t>(g_cameraParameters.cxrgb);
        containerInfo->centerRGBY = static_cast<int32_t>(g_cameraParameters.cyrgb);
        containerInfo->highCheckPoints = heightAddCount;
        containerInfo->highFlag = s_upperCleanCells.size()
            > static_cast<size_t>(std::max(0, g_heightAlarmCount));

        std::array<Vec3f, 8> leveledCorners = {};
        const auto setCorner = [&](size_t index, float u, float v, float z)
        {
            leveledCorners[index] = {
                outerRectangle.center.x + u * uAxis.x + v * vAxis.x,
                outerRectangle.center.y + u * uAxis.y + v * vAxis.y,
                z
            };
        };
        setCorner(0, -halfTopWidthMm, -halfTopHeightMm, topZ);
        setCorner(1, halfTopWidthMm, -halfTopHeightMm, topZ);
        setCorner(2, halfTopWidthMm, halfTopHeightMm, topZ);
        setCorner(3, -halfTopWidthMm, halfTopHeightMm, topZ);
        setCorner(4, -0.5f * bottomWidthMm, -0.5f * bottomHeightMm, g_backgroundHeightMm);
        setCorner(5, 0.5f * bottomWidthMm, -0.5f * bottomHeightMm, g_backgroundHeightMm);
        setCorner(6, 0.5f * bottomWidthMm, 0.5f * bottomHeightMm, g_backgroundHeightMm);
        setCorner(7, -0.5f * bottomWidthMm, 0.5f * bottomHeightMm, g_backgroundHeightMm);

        {
            std::lock_guard<std::mutex> lock(g_depthBoxPointsMutex);
            g_depthBoxPoints.resize(leveledCorners.size());
            for (size_t index = 0; index < leveledCorners.size(); ++index)
            {
                const Vec3f cameraPoint = g_rotInverse.MulVec(leveledCorners[index]);
                g_depthBoxPoints[index] = convertCloudToDepth(
                    cameraPoint.x, cameraPoint.y, cameraPoint.z);
            }
        }

        {
            std::lock_guard<std::mutex> lock(g_rgbHighPointsMutex);
            g_rgbHighPoints.clear();
            if (g_rgbHighPoints.capacity() < s_upperCleanCells.size())
            {
                g_rgbHighPoints.reserve(s_upperCleanCells.size());
            }
            for (int cellIndex : s_upperCleanCells)
            {
                const Vec3f cameraPoint = g_rotInverse.MulVec(s_cellPoint[cellIndex]);
                g_rgbHighPoints.push_back(convertCloudToRGB(
                    cameraPoint.x, cameraPoint.y, cameraPoint.z));
            }
        }

        const double elapsedMs = std::chrono::duration<double, std::milli>(
            std::chrono::steady_clock::now() - startTime).count();
        containerInfo->timeout = static_cast<float>(elapsedMs);
        return containerInfo;
    }

    /** 工作线程串行执行背景标定与量方，保证静态复用缓冲区无并发写入。 */
    void WorkerThreadFunc()
    {
        while (g_workerRunning.load(std::memory_order_acquire))
        {
            CloudTask task;
            {
                std::unique_lock<std::mutex> lock(g_queueMutex);
                g_queueCondition.wait(lock, []
                {
                    return !g_taskQueue.empty()
                        || !g_workerRunning.load(std::memory_order_relaxed);
                });
                if (!g_workerRunning.load(std::memory_order_relaxed))
                {
                    break;
                }
                task = std::move(g_taskQueue.front());
                g_taskQueue.pop();
            }
            if (task.mode == TaskMode_Exit)
            {
                break;
            }

            try
            {
                const float* rawData = task.pointData.empty() ? nullptr : task.pointData.data();
                const size_t pointCount = task.pointData.size() / 3;
                if (task.mode == TaskMode_BackGround)
                {
                    if (CalibrateBackgroundPlane(rawData, task.width, task.height))
                    {
                        g_getBackZoom = true;
                        std::unique_ptr<ContainerInfo> backgroundInfo(CalBackPoints(
                            rawData, pointCount, task.width, task.height));
                        EmitEvent(0, "Ready");
                    }
                    else
                    {
                        g_bgCalibrated.store(false, std::memory_order_release);
                    }
                }
                else if (task.mode == TaskMode_GetVol
                    && g_bgCalibrated.load(std::memory_order_acquire))
                {
                    std::unique_ptr<ContainerInfo> information(CalBackPoints(
                        rawData, pointCount, task.width, task.height));
                    if (information != nullptr)
                    {
                        EmitEvent(200, "MEASURE_SUCCESS");
                        if (g_measurementCallback != nullptr)
                        {
                            g_measurementCallback(information.get());
                        }
                    }
                }
            }
            catch (...)
            {
                if (task.mode == TaskMode_BackGround)
                {
                    g_bgCalibrated.store(false, std::memory_order_release);
                }
                EmitEvent(400, "FAILED_TO_OBTAIN_THE_PLANE");
            }
        }
    }

    /** 按需创建唯一工作线程；重复调用不会启动第二个消费者。 */
    void StartWorkerIfNeeded()
    {
        if (g_workerThread.joinable())
        {
            return;
        }
        g_workerRunning.store(true, std::memory_order_release);
        g_workerThread = std::thread(WorkerThreadFunc);
    }

    /** 停止工作线程并丢弃未处理任务，供断开和卸载阶段安全释放资源。 */
    void StopWorker()
    {
        g_workerRunning.store(false, std::memory_order_release);
        {
            std::lock_guard<std::mutex> lock(g_queueMutex);
            std::queue<CloudTask> emptyQueue;
            g_taskQueue.swap(emptyQueue);
        }
        g_queueCondition.notify_all();
        if (g_workerThread.joinable())
        {
            g_workerThread.join();
        }
    }

    /** 构造既有热色图同序的 256 项 BGR 查找表。 */
    std::array<uint8_t, 256 * 3> BuildHotColormapLut()
    {
        std::array<uint8_t, 256 * 3> lookup = {};
        for (int value = 0; value < 256; ++value)
        {
            const float normalized = static_cast<float>(value) / 255.0f;
            const float red = std::min(1.0f, 2.5f * normalized);
            const float green = std::max(0.0f, std::min(1.0f, 2.5f * normalized - 1.0f));
            const float blue = std::max(0.0f, std::min(1.0f, 4.0f * normalized - 3.0f));
            lookup[value * 3] = static_cast<uint8_t>(std::round(blue * 255.0f));
            lookup[value * 3 + 1] = static_cast<uint8_t>(std::round(green * 255.0f));
            lookup[value * 3 + 2] = static_cast<uint8_t>(std::round(red * 255.0f));
        }
        return lookup;
    }

    /** 写入一个已裁剪检查的 BGR 像素。 */
    void PutPixelBgr(
        std::vector<uint8_t>& image,
        int width,
        int height,
        int x,
        int y,
        uint8_t blue,
        uint8_t green,
        uint8_t red)
    {
        if (x < 0 || y < 0 || x >= width || y >= height)
        {
            return;
        }
        const size_t offset = (static_cast<size_t>(y) * width + x) * 3;
        image[offset] = blue;
        image[offset + 1] = green;
        image[offset + 2] = red;
    }

    /** 用 Bresenham 算法绘制 1 或 2 像素粗细的 BGR 线段。 */
    void DrawLineBgr(
        std::vector<uint8_t>& image,
        int width,
        int height,
        Point2i first,
        Point2i second,
        uint8_t blue,
        uint8_t green,
        uint8_t red,
        int thickness)
    {
        int x = first.x;
        int y = first.y;
        const int deltaX = std::abs(second.x - first.x);
        const int stepX = first.x < second.x ? 1 : -1;
        const int deltaY = -std::abs(second.y - first.y);
        const int stepY = first.y < second.y ? 1 : -1;
        int error = deltaX + deltaY;
        for (;;)
        {
            PutPixelBgr(image, width, height, x, y, blue, green, red);
            if (thickness >= 2)
            {
                PutPixelBgr(image, width, height, x + 1, y, blue, green, red);
                PutPixelBgr(image, width, height, x, y + 1, blue, green, red);
                PutPixelBgr(image, width, height, x + 1, y + 1, blue, green, red);
            }
            if (x == second.x && y == second.y)
            {
                break;
            }
            const int doubledError = 2 * error;
            if (doubledError >= deltaY)
            {
                error += deltaY;
                x += stepX;
            }
            if (doubledError <= deltaX)
            {
                error += deltaX;
                y += stepY;
            }
        }
    }

    /** 绘制轴对齐矩形边框，坐标超出图像时由像素函数裁剪。 */
    void DrawRectBgr(
        std::vector<uint8_t>& image,
        int width,
        int height,
        Point2i topLeft,
        int rectangleWidth,
        int rectangleHeight,
        uint8_t blue,
        uint8_t green,
        uint8_t red)
    {
        const Point2i topRight = { topLeft.x + rectangleWidth, topLeft.y };
        const Point2i bottomRight = {
            topLeft.x + rectangleWidth, topLeft.y + rectangleHeight
        };
        const Point2i bottomLeft = { topLeft.x, topLeft.y + rectangleHeight };
        DrawLineBgr(image, width, height, topLeft, topRight, blue, green, red, 1);
        DrawLineBgr(image, width, height, topRight, bottomRight, blue, green, red, 1);
        DrawLineBgr(image, width, height, bottomRight, bottomLeft, blue, green, red, 1);
        DrawLineBgr(image, width, height, bottomLeft, topLeft, blue, green, red, 1);
    }

    /** 绘制闭合四边形；少于三个点时忽略。 */
    void DrawPolygonBgr(
        std::vector<uint8_t>& image,
        int width,
        int height,
        const Point2i* points,
        size_t pointCount,
        uint8_t blue,
        uint8_t green,
        uint8_t red,
        int thickness)
    {
        if (points == nullptr || pointCount < 3)
        {
            return;
        }
        for (size_t index = 0; index < pointCount; ++index)
        {
            DrawLineBgr(image, width, height, points[index], points[(index + 1) % pointCount],
                blue, green, red, thickness);
        }
    }

    /** 以给定透明度混合实心圆，用于 RGB 图上的超高点。 */
    void DrawFilledCircleAlphaBgr(
        std::vector<uint8_t>& image,
        int width,
        int height,
        Point2i center,
        int radius,
        uint8_t blue,
        uint8_t green,
        uint8_t red,
        float alpha)
    {
        const int radiusSquared = radius * radius;
        for (int offsetY = -radius; offsetY <= radius; ++offsetY)
        {
            for (int offsetX = -radius; offsetX <= radius; ++offsetX)
            {
                if (offsetX * offsetX + offsetY * offsetY > radiusSquared)
                {
                    continue;
                }
                const int x = center.x + offsetX;
                const int y = center.y + offsetY;
                if (x < 0 || y < 0 || x >= width || y >= height)
                {
                    continue;
                }
                const size_t pixelOffset = (static_cast<size_t>(y) * width + x) * 3;
                image[pixelOffset] = static_cast<uint8_t>(
                    alpha * blue + (1.0f - alpha) * image[pixelOffset]);
                image[pixelOffset + 1] = static_cast<uint8_t>(
                    alpha * green + (1.0f - alpha) * image[pixelOffset + 1]);
                image[pixelOffset + 2] = static_cast<uint8_t>(
                    alpha * red + (1.0f - alpha) * image[pixelOffset + 2]);
            }
        }
    }

    /** 在字节数组指定偏移写入 little-endian 16 位整数。 */
    void WriteLittleEndian16(std::vector<uint8_t>& bytes, size_t offset, uint16_t value)
    {
        bytes[offset] = static_cast<uint8_t>(value);
        bytes[offset + 1] = static_cast<uint8_t>(value >> 8);
    }

    /** 在字节数组指定偏移写入 little-endian 32 位整数。 */
    void WriteLittleEndian32(std::vector<uint8_t>& bytes, size_t offset, uint32_t value)
    {
        bytes[offset] = static_cast<uint8_t>(value);
        bytes[offset + 1] = static_cast<uint8_t>(value >> 8);
        bytes[offset + 2] = static_cast<uint8_t>(value >> 16);
        bytes[offset + 3] = static_cast<uint8_t>(value >> 24);
    }

    /** 把连续顶向下 BGR 数据编码为标准 24 位、底向上、行四字节对齐 BMP。 */
    bool EncodeBmp24(
        int width,
        int height,
        const uint8_t* bgrData,
        std::vector<uint8_t>& outputBmp)
    {
        if (width <= 0 || height <= 0 || bgrData == nullptr)
        {
            return false;
        }
        const uint64_t sourceRowBytes = static_cast<uint64_t>(width) * 3;
        const uint64_t outputRowBytes = (sourceRowBytes + 3) & ~uint64_t(3);
        const uint64_t pixelBytes = outputRowBytes * static_cast<uint64_t>(height);
        const uint64_t totalBytes = 54 + pixelBytes;
        if (totalBytes > std::numeric_limits<uint32_t>::max()
            || totalBytes > outputBmp.max_size())
        {
            return false;
        }

        outputBmp.assign(static_cast<size_t>(totalBytes), 0);
        WriteLittleEndian16(outputBmp, 0, 0x4D42);
        WriteLittleEndian32(outputBmp, 2, static_cast<uint32_t>(totalBytes));
        WriteLittleEndian32(outputBmp, 10, 54);
        WriteLittleEndian32(outputBmp, 14, 40);
        WriteLittleEndian32(outputBmp, 18, static_cast<uint32_t>(width));
        WriteLittleEndian32(outputBmp, 22, static_cast<uint32_t>(height));
        WriteLittleEndian16(outputBmp, 26, 1);
        WriteLittleEndian16(outputBmp, 28, 24);
        WriteLittleEndian32(outputBmp, 34, static_cast<uint32_t>(pixelBytes));
        for (int outputRow = 0; outputRow < height; ++outputRow)
        {
            const int sourceRow = height - 1 - outputRow;
            std::memcpy(
                outputBmp.data() + 54 + static_cast<size_t>(outputRowBytes) * outputRow,
                bgrData + static_cast<size_t>(sourceRowBytes) * sourceRow,
                static_cast<size_t>(sourceRowBytes));
        }
        return true;
    }

    /** 生成深度伪彩色 BMP，并叠加背景区、安全区和棱台边框。 */
    void PublishDepthFrame(const AS_SDK_Data_s* data)
    {
        if (!g_getDepth || g_depthCallback == nullptr || data->depthImg.data == nullptr
            || data->depthImg.size <= 0 || data->depthImg.width <= 0 || data->depthImg.height <= 0)
        {
            return;
        }
        const int width = data->depthImg.width;
        const int height = data->depthImg.height;
        const size_t pixelCount = static_cast<size_t>(width) * height;
        if (pixelCount > std::numeric_limits<size_t>::max() / 3
            || static_cast<size_t>(data->depthImg.size) < pixelCount * sizeof(uint16_t))
        {
            return;
        }

        const uint16_t* depth = static_cast<const uint16_t*>(data->depthImg.data);
        uint16_t minimumDepth = std::numeric_limits<uint16_t>::max();
        uint16_t maximumDepth = 0;
        for (size_t index = 0; index < pixelCount; ++index)
        {
            minimumDepth = std::min(minimumDepth, depth[index]);
            maximumDepth = std::max(maximumDepth, depth[index]);
        }
        static const std::array<uint8_t, 256 * 3> hotLookup = BuildHotColormapLut();
        std::vector<uint8_t> image(pixelCount * 3);
        const double scale = maximumDepth > minimumDepth
            ? 255.0 / (maximumDepth - minimumDepth)
            : 0.0;
        for (size_t index = 0; index < pixelCount; ++index)
        {
            const int gray = static_cast<int>(std::round((depth[index] - minimumDepth) * scale));
            image[index * 3] = hotLookup[gray * 3];
            image[index * 3 + 1] = hotLookup[gray * 3 + 1];
            image[index * 3 + 2] = hotLookup[gray * 3 + 2];
        }

        DrawRectBgr(image, width, height, g_backLeftUp,
            g_backImageWidth, g_backImageHeight, 0, 255, 0);
        DrawRectBgr(image, width, height, g_safeLeftUp,
            g_safeImageWidth, g_safeImageHeight, 255, 0, 0);
        std::vector<Point2i> boxPoints;
        {
            std::lock_guard<std::mutex> lock(g_depthBoxPointsMutex);
            boxPoints = g_depthBoxPoints;
        }
        if (boxPoints.size() == 8)
        {
            DrawPolygonBgr(image, width, height, boxPoints.data(), 4, 0, 255, 0, 2);
            DrawPolygonBgr(image, width, height, boxPoints.data() + 4, 4, 0, 0, 255, 2);
        }

        std::vector<uint8_t> bitmap;
        if (EncodeBmp24(width, height, image.data(), bitmap)
            && bitmap.size() <= static_cast<size_t>(std::numeric_limits<int32_t>::max()))
        {
            g_depthCallback(bitmap.data(), static_cast<int32_t>(bitmap.size()));
        }
    }

    /** 生成 RGB BMP，并以 0.55 alpha 叠加半径 4 像素的超高点。 */
    void PublishColorFrame(const AS_SDK_Data_s* data)
    {
        if (!g_getColor || g_colorCallback == nullptr || data->rgbImg.data == nullptr
            || data->rgbImg.size <= 0 || data->rgbImg.width <= 0 || data->rgbImg.height <= 0)
        {
            return;
        }
        const int width = data->rgbImg.width;
        const int height = data->rgbImg.height;
        const size_t pixelCount = static_cast<size_t>(width) * height;
        if (pixelCount > std::numeric_limits<size_t>::max() / 3
            || static_cast<size_t>(data->rgbImg.size) < pixelCount * 3)
        {
            return;
        }

        std::vector<uint8_t> image(pixelCount * 3);
        std::memcpy(image.data(), data->rgbImg.data, image.size());
        std::vector<Point2i> highPoints;
        {
            std::lock_guard<std::mutex> lock(g_rgbHighPointsMutex);
            highPoints = g_rgbHighPoints;
        }
        for (const Point2i& point : highPoints)
        {
            DrawFilledCircleAlphaBgr(image, width, height, point, 4, 0, 0, 255, 0.55f);
        }

        std::vector<uint8_t> bitmap;
        if (EncodeBmp24(width, height, image.data(), bitmap)
            && bitmap.size() <= static_cast<size_t>(std::numeric_limits<int32_t>::max()))
        {
            g_colorCallback(bitmap.data(), static_cast<int32_t>(bitmap.size()));
        }
    }

    /** 把最新量方请求压入单消费者队列，并用新测量帧替换尚未处理的旧测量帧。 */
    void QueuePointCloudTask(const AS_SDK_Data_s* data)
    {
        if ((!g_requestBackground.load(std::memory_order_relaxed)
            && !g_requestVolume.load(std::memory_order_relaxed))
            || data->pointCloud.data == nullptr || data->pointCloud.size <= 0)
        {
            return;
        }
        const bool requestBackground = g_requestBackground.exchange(false);
        const bool requestVolume = g_requestVolume.exchange(false);
        if (!requestBackground && !requestVolume)
        {
            return;
        }

        const int width = data->pointCloud.width;
        const int height = data->pointCloud.height;
        const size_t pointCount = static_cast<size_t>(data->pointCloud.size) / (sizeof(float) * 3);
        const size_t expectedPointCount = width > 0 && height > 0
            ? static_cast<size_t>(width) * height
            : 0;
        const float* rawData = static_cast<const float*>(data->pointCloud.data);
        if (rawData == nullptr || width <= 0 || height <= 0 || pointCount < expectedPointCount)
        {
            return;
        }

        CloudTask newTask;
        newTask.mode = requestBackground ? TaskMode_BackGround : TaskMode_GetVol;
        newTask.width = width;
        newTask.height = height;
        newTask.pointData.assign(rawData, rawData + pointCount * 3);
        StartWorkerIfNeeded();
        {
            std::lock_guard<std::mutex> lock(g_queueMutex);
            std::queue<CloudTask> prioritizedTasks;
            CloudTask pendingVolumeTask;
            bool hasPendingVolumeTask = false;
            while (!g_taskQueue.empty())
            {
                CloudTask queuedTask = std::move(g_taskQueue.front());
                g_taskQueue.pop();
                if (queuedTask.mode == TaskMode_GetVol)
                {
                    pendingVolumeTask = std::move(queuedTask);
                    hasPendingVolumeTask = true;
                }
                else
                {
                    prioritizedTasks.push(std::move(queuedTask));
                }
            }
            if (newTask.mode == TaskMode_BackGround)
            {
                prioritizedTasks.push(std::move(newTask));
                if (hasPendingVolumeTask)
                {
                    prioritizedTasks.push(std::move(pendingVolumeTask));
                }
            }
            else
            {
                prioritizedTasks.push(std::move(newTask));
            }
            g_taskQueue.swap(prioritizedTasks);
        }
        g_queueCondition.notify_one();
    }

    /** 相机帧回调仅绘图、复制最新点云任务和首次读取内参；所有异常在 ABI 边界截断。 */
    void onNewFrame(AS_CAM_PTR camera, const AS_SDK_Data_s* data, void* privateData)
    {
        (void)camera;
        (void)privateData;
        try
        {
            if (data == nullptr)
            {
                return;
            }
            PublishDepthFrame(data);
            PublishColorFrame(data);
            QueuePointCloudTask(data);

            if (g_getFirstPoints)
            {
                g_getFirstPoints = false;
                std::memset(&g_cameraParameters, 0, sizeof(g_cameraParameters));
                const int result = AS_SDK_GetCamParameter(g_camera, &g_cameraParameters);
                if (result == 0)
                {
                    EmitEvent(0, "CAMERA_OPEN_SUCCESS");
                }
            }
        }
        catch (...)
        {
        }
    }

    /** 处理热拔出，关闭当前句柄并按自动重连设置更新状态。 */
    void onDetached(AS_CAM_ATTR_S* attributes, void* privateData)
    {
        (void)attributes;
        (void)privateData;
        g_deviceFromList = false;
        if (g_camera == nullptr)
        {
            return;
        }
        AS_CAM_ATTR_S currentAttributes = {};
        if (AS_SDK_GetCameraAttrs(g_camera, currentAttributes) < 0)
        {
            EmitEvent(-1, "CAMERA_ERROR");
            return;
        }
        AS_SDK_StopStream(g_camera, 0);
        AS_SDK_CloseCamera(g_camera);
        if (AS_SDK_DestoryCamHandle(g_camera) == 0)
        {
            g_camera = nullptr;
        }
        g_bgCalibrated.store(false, std::memory_order_release);
        g_appState = g_autoReconnect ? AppState_Listening : AppState_Inited;
        EmitEvent(-1, "CAMERA_DETACHED");
    }

    /** 处理热插入，创建相机句柄、注册帧回调并开始采集。 */
    void onAttached(AS_CAM_ATTR_S* attributes, void* privateData)
    {
        g_deviceFromList = false;
        int result = AS_SDK_CreateCamHandle(g_camera, attributes);
        if (result != 0)
        {
            EmitEvent(-2, "CREATE_HANDLE_FAILED");
            return;
        }
        AS_SDK_CAM_MODEL_E cameraModel = AS_SDK_CAM_MODEL_HP60C;
        AS_SDK_GetCameraModel(g_camera, cameraModel);
        const std::string configurationFile = g_alignedAndOrdered == 1
            ? "AlignedAndOrdered.json"
            : "NotAlignedAndOrdered.json";
        result = AS_SDK_OpenCamera(g_camera, configurationFile.c_str());
        if (result < 0)
        {
            AS_SDK_DestoryCamHandle(g_camera);
            g_camera = nullptr;
            EmitEvent(-2, "OPEN_CAMERA_FAILED");
            return;
        }

        char serialNumber[64] = {};
        if (AS_SDK_GetSerialNumber(g_camera, serialNumber, sizeof(serialNumber)) == 0)
        {
            EmitEvent(301, serialNumber);
        }
        AS_CAM_Stream_Cb_s streamCallback = {};
        streamCallback.callback = onNewFrame;
        streamCallback.privateData = privateData;
        result = AS_SDK_RegisterStreamCallback(g_camera, &streamCallback);
        if (result != 0)
        {
            AS_SDK_CloseCamera(g_camera);
            AS_SDK_DestoryCamHandle(g_camera);
            g_camera = nullptr;
            EmitEvent(-2, "REGISTER_STREAM_CB_FAILED");
            return;
        }
        result = AS_SDK_StartStream(g_camera, 0);
        if (result < 0)
        {
            AS_SDK_CloseCamera(g_camera);
            AS_SDK_DestoryCamHandle(g_camera);
            g_camera = nullptr;
            EmitEvent(-2, "START_STREAM_FAILED");
            return;
        }
        g_getFirstPoints = true;
        g_appState = AppState_Capturing;
        EmitEvent(0, "CAMERA_CONNECTED");
    }

    /** 释放列表直连或热插拔创建的当前相机句柄。 */
    void CloseCurrentCamera()
    {
        if (g_camera == nullptr)
        {
            return;
        }
        AS_SDK_StopStream(g_camera, 0);
        AS_SDK_CloseCamera(g_camera);
        if (g_deviceFromList)
        {
            AS_SDK_FreeCameraList(g_deviceList);
            g_deviceList.clear();
            g_deviceFromList = false;
        }
        else
        {
            AS_SDK_DestoryCamHandle(g_camera);
        }
        g_camera = nullptr;
    }
}

/** 初始化 SDK 并复制可选的 C# Setting 参数。 */
SIEANS_STATUS AppInit(void* buf)
{
    if (g_appState != AppState_Uninit)
    {
        EmitEvent(-999, "ALREADY_INITED");
        return -1;
    }
    const Setting* setting = static_cast<const Setting*>(buf);
    if (setting != nullptr)
    {
        g_backDistanceThresholdMm = setting->backDistanceThreshold;
        g_backMaxIterations = setting->backMaxIterations;
        g_heightFilterMm = setting->heightFilter;
        g_heightAlarmCount = setting->heightAlarmCount;
        g_voxelSizeMm = setting->volSize;
        g_outlierRadiusMm = setting->outlierRemovalRadiusSearch;
        g_outlierMinimumNeighbors = setting->outlierRemovalMinNeighborsInRadius;
        g_checkRoiLength = setting->checkROILength;
        g_checkRoiWidth = setting->checkROIWidth;
        g_filterHeightUpperMm = setting->filterHeightUpper;
        g_filterHeightDownMm = setting->filterHeightDown;
        g_containerLengthMm = setting->cantainrLength;
        g_containerWidthMm = setting->cantainrWidth;
        g_containerHeightMm = setting->cantainrHeight;
        g_alignedAndOrdered = setting->alignedAndOrdered;
        g_fixLengthMm = setting->fixLength;
        g_fixWidthMm = setting->fixWidth;
        g_topMarginLengthMm = setting->topMarginLength >= 0.0f
            ? setting->topMarginLength : 40.0f;
        g_topMarginWidthMm = setting->topMarginWidth >= 0.0f
            ? setting->topMarginWidth : 20.0f;
        g_bottomMarginLengthMm = setting->bottomMarginLength >= 0.0f
            ? setting->bottomMarginLength : 75.0f;
        g_bottomMarginWidthMm = setting->bottomMarginWidth >= 0.0f
            ? setting->bottomMarginWidth : 55.0f;
    }
    const int result = AS_SDK_Init();
    if (result > 0)
    {
        EmitEvent(-999, "SDK_INIT_ERROR");
        return -1;
    }
    char sdkVersion[64] = {};
    if (AS_SDK_GetSwVersion(sdkVersion, sizeof(sdkVersion)) == 0)
    {
        EmitEvent(300, sdkVersion);
    }
    g_bgCalibrated.store(false, std::memory_order_release);
    g_getFirstPoints = true;
    g_appState = AppState_Inited;
    return 0;
}

/** 注册量方结果回调。 */
SIEANS_STATUS AppDataModuleEnable(PropertyID grabModule, AppPm_Cb callback)
{
    if (grabModule == I_PROPERTY_bool_GRAB_PM)
    {
        g_measurementCallback = callback;
    }
    return 0;
}

/** 注册深度图或彩色图 BMP 回调。 */
SIEANS_STATUS AppModuleEnable(PropertyID grabModule, App_Cb callback)
{
    switch (grabModule)
    {
    case I_PROPERTY_bool_GRAB_DEPTH:
        g_getDepth = true;
        g_depthCallback = callback;
        break;
    case I_PROPERTY_bool_GRAB_COLOR:
        g_getColor = true;
        g_colorCallback = callback;
        break;
    default:
        break;
    }
    return 0;
}

/** 注册状态与诊断事件回调。 */
SIEANS_STATUS AppSetEventCallback(AppEvent_Cb callback)
{
    g_eventCallback = callback;
    return 0;
}

/** 启动 USB 热插拔监听，连接后由 onAttached 自动开始采集。 */
SIEANS_STATUS AppConnect(void)
{
    if (g_appState != AppState_Inited)
    {
        EmitEvent(-998, "NOT_INITED_OR_ALREADY_LISTENING");
        return -1;
    }
    AS_LISTENER_CALLBACK_S listener = {};
    listener.onAttached = onAttached;
    listener.onDetached = onDetached;
    listener.privateData = nullptr;
    if (AS_SDK_StartListener(listener, AS_LISTENNER_TYPE_USB, true) != 0)
    {
        EmitEvent(-998, "START_LISTENER_FAILED");
        return -1;
    }
    g_appState = AppState_Listening;
    return 0;
}

/** 通过相机列表直连第一台设备，失败时保持 Inited 供调用方回退到监听模式。 */
SIEANS_STATUS AppConnectByList(void)
{
    if (g_appState != AppState_Inited)
    {
        EmitEvent(-998, "NOT_INITED");
        return -1;
    }
    if (g_camera != nullptr)
    {
        EmitEvent(-998, "ALREADY_CONNECTED");
        return -1;
    }

    AS_SDK_FreeCameraList(g_deviceList);
    g_deviceList.clear();
    AS_SDK_GetCameraList(g_deviceList);
    if (g_deviceList.empty())
    {
        EmitEvent(-999, "CAMERA_NOT_FOUND");
        return -1;
    }
    g_camera = g_deviceList.front();
    g_deviceFromList = true;
    const std::string configurationFile = g_alignedAndOrdered == 1
        ? "AlignedAndOrdered.json"
        : "NotAlignedAndOrdered.json";
    int result = AS_SDK_OpenCamera(g_camera, configurationFile.c_str());
    if (result < 0)
    {
        Sleep(1500);
        result = AS_SDK_OpenCamera(g_camera, configurationFile.c_str());
    }
    if (result < 0)
    {
        CloseCurrentCamera();
        EmitEvent(-2, "OPEN_CAMERA_FAILED");
        return -1;
    }

    char serialNumber[64] = {};
    if (AS_SDK_GetSerialNumber(g_camera, serialNumber, sizeof(serialNumber)) == 0)
    {
        EmitEvent(301, serialNumber);
    }
    AS_CAM_Stream_Cb_s streamCallback = {};
    streamCallback.callback = onNewFrame;
    streamCallback.privateData = nullptr;
    result = AS_SDK_RegisterStreamCallback(g_camera, &streamCallback);
    if (result != 0)
    {
        CloseCurrentCamera();
        EmitEvent(-2, "REGISTER_STREAM_CB_FAILED");
        return -1;
    }
    result = AS_SDK_StartStream(g_camera, 0);
    if (result < 0)
    {
        CloseCurrentCamera();
        EmitEvent(-2, "START_STREAM_FAILED");
        return -1;
    }
    g_getFirstPoints = true;
    g_appState = AppState_Capturing;
    EmitEvent(0, "CAMERA_CONNECTED");
    return 0;
}

/** 停止监听和当前相机并回到已初始化状态。 */
SIEANS_STATUS AppDisconnect(void)
{
    g_bgCalibrated.store(false, std::memory_order_release);
    AS_SDK_StopListener();
    CloseCurrentCamera();
    ClearMeasurementOverlays();
    g_appState = AppState_Inited;
    return 0;
}

/** 设置拔出后的自动重连状态。 */
SIEANS_STATUS AppSetAutoReconnect(int32_t enable)
{
    g_autoReconnect = enable ? 1 : 0;
    return 0;
}

/** 查询当前 SDK 生命周期状态；空输出指针返回失败。 */
SIEANS_STATUS AppGetState(AppState* outState)
{
    if (outState == nullptr)
    {
        return -1;
    }
    *outState = g_appState;
    return 0;
}

/** 在已连接设备上恢复流采集。 */
SIEANS_STATUS AppStartCapture(void)
{
    if (g_camera == nullptr)
    {
        EmitEvent(-997, "NO_DEVICE");
        return -1;
    }
    if (g_appState == AppState_Capturing)
    {
        return 0;
    }
    if (AS_SDK_StartStream(g_camera, 0) != 0)
    {
        EmitEvent(-997, "START_STREAM_FAILED");
        return -1;
    }
    g_appState = AppState_Capturing;
    return 0;
}

/** 停止流采集但保留设备连接。 */
SIEANS_STATUS AppStopCapture(void)
{
    if (g_camera == nullptr)
    {
        return 0;
    }
    AS_SDK_StopStream(g_camera, 0);
    g_appState = AppState_Connected;
    return 0;
}

/** 停止线程、监听和相机，反初始化 SDK 并清空发布状态。 */
SIEANS_STATUS AppRelease(void)
{
    g_bgCalibrated.store(false, std::memory_order_release);
    StopWorker();
    AS_SDK_StopListener();
    CloseCurrentCamera();
    if (!g_deviceList.empty())
    {
        AS_SDK_FreeCameraList(g_deviceList);
        g_deviceList.clear();
    }
    ClearMeasurementOverlays();
    AS_SDK_Deinit();
    g_appState = AppState_Uninit;
    EmitEvent(999, "CAMERA_DISPOSE_SUCCESS");
    return 0;
}

/** 兼容旧启动接口：优先列表直连，失败后启动热插拔监听。 */
SIEANS_STATUS AppStart(void)
{
    const SIEANS_STATUS status = AppConnectByList();
    return status == 0 ? 0 : AppConnect();
}

/** 兼容旧停止接口：停止流并断开设备。 */
SIEANS_STATUS AppStop(void)
{
    AppStopCapture();
    return AppDisconnect();
}

/** 请求下一帧执行背景标定或量方；mode 保留用于 ABI 兼容。 */
SIEANS_STATUS AppGetLoop(bool setBackground, bool getHeightGround, int mode)
{
    (void)mode;
    if (setBackground)
    {
        g_requestBackground.store(true, std::memory_order_release);
    }
    else
    {
        g_requestVolume.store(getHeightGround, std::memory_order_release);
    }
    return 0;
}

/** 保留旧的单次计算入口；实际计算由 AppGetLoop 请求下一帧。 */
SIEANS_STATUS AppCalcOnce(void)
{
    return 0;
}

/** 保留属性读取 ABI；当前版本没有可读属性负载。 */
SIEANS_STATUS AppReadProperty(PropertyID propId, void* buffer, int32_t bufferLength)
{
    (void)propId;
    (void)buffer;
    (void)bufferLength;
    return 0;
}

/** 写入运行设置、背景区、安全区或覆盖层显示开关。 */
SIEANS_STATUS AppWriteProperty(PropertyID propId, void* buffer, int32_t bufferLength)
{
    (void)bufferLength;
    if (buffer == nullptr)
    {
        return -1;
    }
    switch (propId)
    {
    case I_PROPERTY_int_ALL_SETTING:
    {
        const Setting* setting = static_cast<const Setting*>(buffer);
        g_backDistanceThresholdMm = setting->backDistanceThreshold;
        g_backMaxIterations = setting->backMaxIterations;
        g_heightFilterMm = setting->heightFilter;
        g_heightAlarmCount = setting->heightAlarmCount;
        g_voxelSizeMm = setting->volSize;
        g_outlierRadiusMm = setting->outlierRemovalRadiusSearch;
        g_outlierMinimumNeighbors = setting->outlierRemovalMinNeighborsInRadius;
        g_checkRoiLength = setting->checkROILength;
        g_checkRoiWidth = setting->checkROIWidth;
        g_filterHeightUpperMm = setting->filterHeightUpper;
        g_filterHeightDownMm = setting->filterHeightDown;
        g_containerLengthMm = setting->cantainrLength;
        g_containerWidthMm = setting->cantainrWidth;
        g_containerHeightMm = setting->cantainrHeight;
        g_alignedAndOrdered = setting->alignedAndOrdered;
        g_fixLengthMm = setting->fixLength;
        g_fixWidthMm = setting->fixWidth;
        g_topMarginLengthMm = setting->topMarginLength >= 0.0f
            ? setting->topMarginLength : 40.0f;
        g_topMarginWidthMm = setting->topMarginWidth >= 0.0f
            ? setting->topMarginWidth : 20.0f;
        g_bottomMarginLengthMm = setting->bottomMarginLength >= 0.0f
            ? setting->bottomMarginLength : 75.0f;
        g_bottomMarginWidthMm = setting->bottomMarginWidth >= 0.0f
            ? setting->bottomMarginWidth : 55.0f;
        break;
    }
    case I_PROPERTY_int_BACK_GROUND_AREA:
    {
        const RearInfo* area = static_cast<const RearInfo*>(buffer);
        g_backLeftUp = { area->left, area->top };
        g_backImageWidth = area->width;
        g_backImageHeight = area->height;
        break;
    }
    case I_PROPERTY_int_SAFE_GROUND_AREA:
    {
        const RearInfo* area = static_cast<const RearInfo*>(buffer);
        g_safeLeftUp = { area->left, area->top };
        g_safeImageWidth = area->width;
        g_safeImageHeight = area->height;
        break;
    }
    case I_PROPERTY_bool_SHOW_BACK:
        g_showBack = *static_cast<const bool*>(buffer);
        break;
    case I_PROPERTY_bool_SHOW_SAFE:
        g_showSafe = *static_cast<const bool*>(buffer);
        break;
    default:
        break;
    }
    return 0;
}

/** 兼容旧反初始化接口。 */
SIEANS_STATUS AppDeinit(void)
{
    return AppRelease();
}
