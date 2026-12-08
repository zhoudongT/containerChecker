// pch.h: 这是预编译标头文件。
// 下方列出的文件仅编译一次，提高了将来生成的生成性能。
// 这还将影响 IntelliSense 性能，包括代码完成和许多代码浏览功能。
// 但是，如果此处列出的文件中的任何一个在生成之间有更新，它们全部都将被重新编译。
// 请勿在此处添加要频繁更新的文件，这将使得性能优势无效。

#ifndef PCH_H
#define PCH_H


#include "framework.h"  

#include <iostream>
#include "as_camera_sdk_api.h"
#include <unordered_map>
#include <opencv2/core/core.hpp>  
#include <opencv2/highgui/highgui.hpp>  
#include <opencv2/core/core.hpp>  
#include <opencv2/opencv.hpp>
#include <boost/thread/thread.hpp>
#include <pcl/common/common_headers.h>
#include <pcl/features/normal_3d.h>
#include <pcl/io/pcd_io.h>
#include <pcl/visualization/pcl_visualizer.h>
#include <pcl/console/parse.h>
#include <pcl/segmentation/sac_segmentation.h>//基于采样一致性分割的类的头文件
#include <pcl/filters/statistical_outlier_removal.h>    //统计滤波头文件
#include <pcl/common/transforms.h>
#include <pcl/filters/passthrough.h>                    //直通滤波器头文件
#include <pcl/sample_consensus/ransac.h>
#include <pcl/sample_consensus/sac_model_circle3D.h>
#include <pcl/filters/extract_indices.h>                //索引提取滤波器头文件
#include <pcl/filters/radius_outlier_removal.h>
#include <pcl/sample_consensus/sac_model_circle.h>
#include<pcl/io/pcd_io.h>
#include<pcl/kdtree/io.h>
#include <pcl/filters/extract_indices.h>
#include <iostream>
#include <pcl/search/kdtree.h>
#include <pcl/segmentation/segment_differences.h> // 获取点云之间差异的头文件
#include <pcl/visualization/pcl_visualizer.h>
#include <boost/thread/thread.hpp>
#include <pcl/filters/covariance_sampling.h>
#include <pcl/filters/normal_space.h>
#include <pcl/kdtree/kdtree_flann.h>
#include <pcl/features/boundary.h>
#include <pcl/ModelCoefficients.h>
#include <pcl/filters/project_inliers.h>
#include <pcl/ModelCoefficients.h>
#include <pcl/point_types.h>
#include <pcl/io/pcd_io.h>
#include <pcl/filters/extract_indices.h>
#include <pcl/filters/voxel_grid.h>
#include <pcl/features/normal_3d.h>
#include <pcl/kdtree/kdtree.h>
#include <pcl/sample_consensus/method_types.h>
#include <pcl/segmentation/sac_segmentation.h>
#include <pcl/segmentation/extract_clusters.h>
#include <pcl/segmentation/min_cut_segmentation.h>
#include <pcl/segmentation/region_growing.h>
#ifdef _WIN32
# ifndef _STDINT_H
#  if defined(_MSC_VER) && _MSC_VER < 1600
typedef __int8            int8_t;
typedef __int16           int16_t;
typedef __int32           int32_t;
typedef __int64           int64_t;
typedef unsigned __int8   uint8_t;
typedef unsigned __int16  uint16_t;
typedef unsigned __int32  uint32_t;
typedef unsigned __int64  uint64_t;
#  else
#   include <stdint.h>
#  endif
# endif
#else
# include <stdint.h>
#endif

public enum I_PROPERSIEANS_LIST
{
	I_PROPERTY_bool_GRAB_DEPTH = 0x00010101,        // 回调函数，深度图画面
	I_PROPERTY_bool_GRAB_COLOR = 0x00010102,        // 回调函数，彩色图画面
	I_PROPERTY_bool_GRAB_PM = 0x00010104,           // 回调函数，获取量方数据
	I_PROPERTY_bool_SHOW_SAFE = 0x00010105,         // 显示安全区框
	I_PROPERTY_bool_SHOW_BACK = 0x00010106,         // 显示背景区框

	I_PROPERTY_int_BACK_GROUND_AREA = 0x70000001,   //背景区
	I_PROPERTY_int_SAFE_GROUND_AREA = 0x70000002,   //安全区
	I_PROPERTY_int_ALL_SETTING = 0x70000004,        //设置参数
};
public enum I_CMD_RESET
{
	I_CMD_RESET_BG_IMAGE = 0x30040001,
	I_CMD_CHANGE_MEASURE_MODE = 0x30040002,
	I_CMD_START_MEASURE = 0x30040005,
	I_CMD_STOP_MEASURE = 0x30040006,
};

typedef I_CMD_RESET CmdID;
typedef I_PROPERSIEANS_LIST PropertyID;
typedef int32_t SIEANS_STATUS;

//------------------------------------------------------------------------------
//  Definitions
//------------------------------------------------------------------------------
#define SIEANS_App_LIB_VERSION_MAJOR       1
#define SIEANS_App_LIB_VERSION_MINOR       0
#define SIEANS_App_LIB_VERSION_PATCH       0 

// DLL 导出：编译本 DLL 时导出，C# 等调用方为 dllimport
#if defined(VOLUMESDKL515_EXPORTS) || defined(SIEANSVOLUMEOBJECT_EXPORTS)
# define SIEANS_App_CAPI extern "C" __declspec(dllexport) SIEANS_STATUS
#else
# define SIEANS_App_CAPI extern "C" __declspec(dllimport) SIEANS_STATUS
#endif

// 运行状态（供 C# 查询或调试）
typedef enum AppState_
{
	AppState_Uninit = 0,
	AppState_Inited,
	AppState_Listening,
	AppState_Connected,
	AppState_Capturing
} AppState;

extern "C"
{
	typedef void(*App_Cb)(unsigned char *buf, long size);
	typedef void(*AppEvent_Cb)(int32_t id, const char* msg);
	typedef void(*AppPm_Cb)(void* packinfo);

	//============ 1. 初始化（加载配置、创建 SDK 对象）============
	SIEANS_App_CAPI AppInit(void * buf);  // buf 为 Setting*，传 NULL 使用默认配置

	//============ 2. 连接/断开（含自动重连）============
	SIEANS_App_CAPI AppConnect(void);        // 启动监听，设备插入时自动连接并开始采集
	SIEANS_App_CAPI AppConnectByList(void);   // 通过 GetCameraList 直连第一台相机（不走热插拔，可避免冷启动 -82）
	SIEANS_App_CAPI AppDisconnect(void);     // 停止监听并断开当前设备，关闭自动重连
	SIEANS_App_CAPI AppSetAutoReconnect(int32_t enable);  // 1=启用断开后自动重连(默认)，0=禁用
	SIEANS_App_CAPI AppGetState(AppState* outState);      // 查询当前状态，供 C# 使用

	//============ 3. 启停采集 ============
	SIEANS_App_CAPI AppStartCapture(void);  // 开始采集（需已连接）
	SIEANS_App_CAPI AppStopCapture(void);   // 停止采集，不断开设备

	//============ 4. 资源释放 ============
	SIEANS_App_CAPI AppRelease(void);  // 停止监听、关闭设备、释放 SDK、清空缓存

	//============ 回调与属性（在 Init 之后、Release 之前调用）============
	SIEANS_App_CAPI AppModuleEnable(PropertyID grabModule, App_Cb callback);
	SIEANS_App_CAPI AppDataModuleEnable(PropertyID grabModule, AppPm_Cb callback);
	SIEANS_App_CAPI AppSetEventCallback(AppEvent_Cb callback);
	SIEANS_App_CAPI AppGetLoop(bool SetBackGround, bool GetHeightGround, int mode);
	SIEANS_App_CAPI AppReadProperty(PropertyID prop_id, void* buf, int32_t buflen);
	SIEANS_App_CAPI AppWriteProperty(PropertyID prop_id, void* buf, int32_t buflen);
	SIEANS_App_CAPI AppCalcOnce(void);

	//============ 兼容旧接口（内部转发到新接口）============
	SIEANS_App_CAPI AppStart(void);   // 等价于 AppConnect() + AppStartCapture()
	SIEANS_App_CAPI AppStop(void);    // 等价于 AppStopCapture() + AppDisconnect()
	SIEANS_App_CAPI AppDeinit(void);  // 等价于 AppRelease()
}
#endif //PCH_H
