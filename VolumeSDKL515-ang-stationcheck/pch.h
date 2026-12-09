#ifndef PCH_H
#define PCH_H

#include "framework.h"
#include "as_camera_sdk_api.h"

#include <stdint.h>

enum I_PROPERSIEANS_LIST
{
    I_PROPERTY_bool_GRAB_DEPTH = 0x00010101,
    I_PROPERTY_bool_GRAB_COLOR = 0x00010102,
    I_PROPERTY_bool_GRAB_PM = 0x00010104,
    I_PROPERTY_bool_SHOW_SAFE = 0x00010105,
    I_PROPERTY_bool_SHOW_BACK = 0x00010106,

    I_PROPERTY_int_BACK_GROUND_AREA = 0x70000001,
    I_PROPERTY_int_SAFE_GROUND_AREA = 0x70000002,
    I_PROPERTY_int_ALL_SETTING = 0x70000004,
};

enum I_CMD_RESET
{
    I_CMD_RESET_BG_IMAGE = 0x30040001,
    I_CMD_CHANGE_MEASURE_MODE = 0x30040002,
    I_CMD_START_MEASURE = 0x30040005,
    I_CMD_STOP_MEASURE = 0x30040006,
};

typedef I_CMD_RESET CmdID;
typedef I_PROPERSIEANS_LIST PropertyID;
typedef int32_t SIEANS_STATUS;

#define SIEANS_App_LIB_VERSION_MAJOR 1
#define SIEANS_App_LIB_VERSION_MINOR 0
#define SIEANS_App_LIB_VERSION_PATCH 0

// DLL 导出：编译本 DLL 时导出，C# 等调用方为 dllimport。
#if defined(VOLUMESDKL515_EXPORTS) || defined(SIEANSVOLUMEOBJECT_EXPORTS)
# define SIEANS_App_CAPI extern "C" __declspec(dllexport) SIEANS_STATUS __cdecl
#else
# define SIEANS_App_CAPI extern "C" __declspec(dllimport) SIEANS_STATUS __cdecl
#endif

// 运行状态供 C# 查询与诊断。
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
    typedef void(*App_Cb)(unsigned char *buf, int32_t size);
    typedef void(*AppEvent_Cb)(int32_t id, const char* msg);
    typedef void(*AppPm_Cb)(void* packinfo);

    // 初始化、连接与采集生命周期。
    SIEANS_App_CAPI AppInit(void * buf);
    SIEANS_App_CAPI AppConnect(void);
    SIEANS_App_CAPI AppConnectByList(void);
    SIEANS_App_CAPI AppDisconnect(void);
    SIEANS_App_CAPI AppSetAutoReconnect(int32_t enable);
    SIEANS_App_CAPI AppGetState(AppState* outState);
    SIEANS_App_CAPI AppStartCapture(void);
    SIEANS_App_CAPI AppStopCapture(void);
    SIEANS_App_CAPI AppRelease(void);

    // 回调与属性在 AppInit 之后、AppRelease 之前使用。
    SIEANS_App_CAPI AppModuleEnable(PropertyID grabModule, App_Cb callback);
    SIEANS_App_CAPI AppDataModuleEnable(PropertyID grabModule, AppPm_Cb callback);
    SIEANS_App_CAPI AppSetEventCallback(AppEvent_Cb callback);
    SIEANS_App_CAPI AppGetLoop(bool SetBackGround, bool GetHeightGround, int mode);
    SIEANS_App_CAPI AppReadProperty(PropertyID prop_id, void* buf, int32_t buflen);
    SIEANS_App_CAPI AppWriteProperty(PropertyID prop_id, void* buf, int32_t buflen);
    SIEANS_App_CAPI AppCalcOnce(void);

    // 旧接口保持原签名并转发到当前生命周期接口。
    SIEANS_App_CAPI AppStart(void);
    SIEANS_App_CAPI AppStop(void);
    SIEANS_App_CAPI AppDeinit(void);
}

#endif
