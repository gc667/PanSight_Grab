//using System;
//using System.Runtime.InteropServices;
//using System.Text;

//namespace SensorCallbackTester
//{
//    internal static class SensorNative
//    {
//        private const string DllName = "SpecSensor.dll";

//        // SDK 加载与卸载
//        [DllImport(DllName, CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
//        public static extern int SI_Load(string licensePath);
//        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
//        public static extern int SI_Unload();

//        // 设备枚举与打开
//        [DllImport(DllName, CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
//        public static extern int SI_GetInt(IntPtr systemHandle, string feature, out long value);
//        [DllImport(DllName, CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
//        public static extern int SI_GetEnumStringByIndex(IntPtr systemHandle, string feature, int index, StringBuilder deviceName, int bufferSize);
//        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
//        public static extern int SI_Open(int deviceIndex, out IntPtr deviceHandle);
//        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
//        public static extern int SI_Close(IntPtr deviceHandle);

//        // 设备初始化与命令
//        [DllImport(DllName, CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
//        public static extern int SI_Command(IntPtr deviceHandle, string command);

//        [DllImport(DllName, CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
//        public static extern int SI_SetFloat(IntPtr handle, string feature, double value);

//        // 回调注册
//        [UnmanagedFunctionPointer(CallingConvention.Cdecl, CharSet = CharSet.Unicode)]
//        public delegate int FeatureCallback(IntPtr deviceHandle, string feature, IntPtr userData);
//        [DllImport(DllName, CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
//        public static extern int SI_RegisterFeatureCallback(IntPtr deviceHandle, string feature, FeatureCallback callback, IntPtr userData);

//        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
//        public delegate int DataCallback(IntPtr buffer, long frameSize, long frameNumber, IntPtr userData);
//        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
//        public static extern int SI_RegisterDataCallback(IntPtr deviceHandle, DataCallback callback, IntPtr userData);

//        // 错误处理
//        [DllImport(DllName, CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
//        public static extern IntPtr SI_GetErrorString(int errorCode);
//        public static bool SI_FAILED(int errorCode) => errorCode != 0;
//    }

//    class Program
//    {
//        private static IntPtr _deviceHandle = IntPtr.Zero;
//        private static readonly StringBuilder _deviceNameBuffer = new StringBuilder(4096);

//        static void Main(string[] args)
//        {
//            try
//            {
//                // 1. 加载 SDK
//                int loadResult = SensorNative.SI_Load("");
//                if (SensorNative.SI_FAILED(loadResult))
//                {
//                    ThrowError(loadResult, "SI_Load");
//                }

//                // 2. 枚举设备并选择
//                int deviceIndex = SelectDevice();
//                if (deviceIndex < 0)
//                {
//                    Console.WriteLine("设备选择失败，程序退出。");
//                    return;
//                }

//                // 3. 打开设备
//                int openResult = SensorNative.SI_Open(deviceIndex, out _deviceHandle);
//                if (SensorNative.SI_FAILED(openResult))
//                {
//                    ThrowError(openResult, "SI_Open");
//                }

//                // 4. 初始化设备
//                int initResult = SensorNative.SI_Command(_deviceHandle, "Initialize");
//                if (SensorNative.SI_FAILED(initResult))
//                {
//                    ThrowError(initResult, "Initialize");
//                }

//                // 5. 注册特征回调（监听帧率和曝光时间）
//                RegisterFeatureCallbacks();

//                // 6. 注册数据回调（监听新帧到达）
//                RegisterDataCallback();

//                // 7. 交互菜单：开始/停止采集
//                ShowMenu();
//            }
//            catch (Exception ex)
//            {
//                Console.WriteLine($"程序异常：{ex.Message}");
//            }
//            finally
//            {
//                // 清理资源
//                if (_deviceHandle != IntPtr.Zero)
//                {
//                    SensorNative.SI_Close(_deviceHandle);
//                }
//                SensorNative.SI_Unload();
//            }
//        }

//        static int SelectDevice()
//        {
//            // 获取设备数量
//            long deviceCount = 0;
//            int getCountResult = SensorNative.SI_GetInt(IntPtr.Zero, "DeviceCount", out deviceCount);
//            if (SensorNative.SI_FAILED(getCountResult))
//            {
//                ThrowError(getCountResult, "SI_GetInt(DeviceCount)");
//                return -1;
//            }

//            Console.WriteLine($"设备数量：{deviceCount}");

//            // 枚举设备名称
//            for (int i = 0; i < deviceCount; i++)
//            {
//                int getDeviceNameResult = SensorNative.SI_GetEnumStringByIndex(IntPtr.Zero, "DeviceName", i, _deviceNameBuffer, _deviceNameBuffer.Capacity);
//                if (SensorNative.SI_FAILED(getDeviceNameResult))
//                {
//                    ThrowError(getDeviceNameResult, $"SI_GetEnumStringByIndex(DeviceName, {i})");
//                    return -1;
//                }
//                Console.WriteLine($"  设备 {i}：{_deviceNameBuffer}");
//            }

//            // 选择设备
//            Console.Write("请选择设备索引：");
//            if (!int.TryParse(Console.ReadLine(), out int deviceIndex) || deviceIndex < 0 || deviceIndex >= deviceCount)
//            {
//                Console.WriteLine("无效的设备索引");
//                return -1;
//            }
//            return deviceIndex;
//        }

//        static void RegisterFeatureCallbacks()
//        {
//            // 注册帧率回调（FeatureCallback1）
//            int regFrameRateResult = SensorNative.SI_RegisterFeatureCallback(
//                _deviceHandle,
//                "Camera.FrameRate",
//                FeatureCallback1,
//                IntPtr.Zero);
//            if (SensorNative.SI_FAILED(regFrameRateResult))
//            {
//                ThrowError(regFrameRateResult, "SI_RegisterFeatureCallback(Camera.FrameRate)");
//            }

//            // 注册曝光时间回调（FeatureCallback1 和 FeatureCallback2）
//            int regExposure1Result = SensorNative.SI_RegisterFeatureCallback(
//                _deviceHandle,
//                "Camera.ExposureTime",
//                FeatureCallback1,
//                IntPtr.Zero);
//            if (SensorNative.SI_FAILED(regExposure1Result))
//            {
//                ThrowError(regExposure1Result, "SI_RegisterFeatureCallback(Camera.ExposureTime, Callback1)");
//            }

//            int regExposure2Result = SensorNative.SI_RegisterFeatureCallback(
//                _deviceHandle,
//                "Camera.ExposureTime",
//                FeatureCallback2,
//                IntPtr.Zero);
//            if (SensorNative.SI_FAILED(regExposure2Result))
//            {
//                ThrowError(regExposure2Result, "SI_RegisterFeatureCallback(Camera.ExposureTime, Callback2)");
//            }
//        }

//        static void RegisterDataCallback()
//        {
//            int regDataResult = SensorNative.SI_RegisterDataCallback(
//                _deviceHandle,
//                DataCallback,
//                IntPtr.Zero);
//            if (SensorNative.SI_FAILED(regDataResult))
//            {
//                ThrowError(regDataResult, "SI_RegisterDataCallback");
//            }
//        }

//        static int FeatureCallback1(IntPtr deviceHandle, string feature, IntPtr userData)
//        {
//            if (feature == "Camera.ExposureTime")
//            {
//                Console.WriteLine("FeatureCallback1：曝光时间变更");
//            }
//            else if (feature == "Camera.FrameRate")
//            {
//                Console.WriteLine("FeatureCallback1：帧率变更");
//            }
//            return 0;
//        }

//        static int FeatureCallback2(IntPtr deviceHandle, string feature, IntPtr userData)
//        {
//            if (feature == "Camera.ExposureTime")
//            {
//                Console.WriteLine("FeatureCallback2：曝光时间变更");
//            }
//            return 0;
//        }

//        static int DataCallback(IntPtr buffer, long frameSize, long frameNumber, IntPtr userData)
//        {
//            Console.WriteLine($"数据回调：帧编号 {frameNumber}，帧大小 {frameSize} 字节");
//            return 0;
//        }

//        static void ShowMenu()
//        {
//            while (true)
//            {
//                Console.WriteLine("\n请选择操作：");
//                Console.WriteLine("  0：退出");
//                Console.WriteLine("  1：开始采集");
//                Console.WriteLine("  2：停止采集");
//                Console.WriteLine("  3：修改帧率");


//                string input = Console.ReadLine();
//                if (input == "0")
//                {
//                    Console.WriteLine("程序退出");
//                    break;
//                }
//                else if (input == "1")
//                {
//                    int startResult = SensorNative.SI_Command(_deviceHandle, "Acquisition.Start");
//                    if (SensorNative.SI_FAILED(startResult))
//                    {
//                        ThrowError(startResult, "Acquisition.Start");
//                    }
//                    Console.WriteLine("开始采集");
//                }
//                else if (input == "2")
//                {
//                    int stopResult = SensorNative.SI_Command(_deviceHandle, "Acquisition.Stop");
//                    if (SensorNative.SI_FAILED(stopResult))
//                    {
//                        ThrowError(stopResult, "Acquisition.Stop");
//                    }
//                    Console.WriteLine("停止采集");
//                }
//                else if (input == "3")
//                {
//                    Console.Write("输入帧率");
//                    if (double.TryParse(Console.ReadLine(), out double frameRate))
//                    {
//                        int setResult = SensorNative.SI_SetFloat(_deviceHandle, "Camera.FrameRate", frameRate);
//                        if (SensorNative.SI_FAILED(setResult)) ThrowError(setResult, "Set Camera.FrameRate");
//                        Console.WriteLine($"已设置帧率为 {frameRate} FPS，特征回调应触发");
//                    }
//                    else          
//                    {
//                        Console.WriteLine("输入无效");
//                    }
//                }
//                else
//                {
//                    Console.WriteLine("无效操作，请重试");
//                }
//            }
//        }

//        static void ThrowError(int errorCode, string operation)
//        {
//            IntPtr errorStrPtr = SensorNative.SI_GetErrorString(errorCode);
//            string errorStr = Marshal.PtrToStringUni(errorStrPtr) ?? "未知错误";
//            throw new Exception($"{operation} 失败，错误码 {errorCode}，错误信息：{errorStr}");
//        }
//    }
//}