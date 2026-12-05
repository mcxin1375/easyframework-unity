using System.Reflection;
using System.Text;
using UnityEngine;

namespace EasyFramework.Profiler
{
    public class ProfilerDeviceEx
    {
        public float AwakeTime;
        public float StartBatteryLevel;
        public long ProcessPssBytes { get; private set; }
        public bool ProcessPssAvailable { get; private set; }
 
        private StringBuilder sb = new StringBuilder();
        private double _nextProcessMemorySampleTime;
#if UNITY_ANDROID && !UNITY_EDITOR
        private AndroidJavaClass _androidDebug;
#endif

        public DeviceProfilerInfo GetProfilerInfo()
        {
            var deviceInfo = new DeviceProfilerInfo();
            
            var fieldInfos = typeof(DeviceProfilerInfo).GetFields(BindingFlags.Instance | BindingFlags.Public);
            foreach (var fieldInfo in fieldInfos)
            {
                var info = typeof(SystemInfo).GetProperty(fieldInfo.Name, BindingFlags.Static | BindingFlags.Public);
                if (info != null) fieldInfo.SetValue(deviceInfo, info.GetValue(null));
            }

            deviceInfo.startBatteryLevel = StartBatteryLevel;
            deviceInfo.batteryLevel = deviceInfo.batteryLevel < 0 ? 100 : (int)(deviceInfo.batteryLevel * 100);
            deviceInfo.monitorDurationSeconds = (long)(Time.realtimeSinceStartup - AwakeTime);
            deviceInfo.processPssBytes = ProcessPssBytes;
            deviceInfo.processPssAvailable = ProcessPssAvailable;

            return deviceInfo;  
        }

        public void SampleProcessMemory()
        {
            double now = Time.unscaledTimeAsDouble;
            if (now < _nextProcessMemorySampleTime) return;
            _nextProcessMemorySampleTime = now + 1;
#if UNITY_ANDROID && !UNITY_EDITOR
            _androidDebug ??= new AndroidJavaClass("android.os.Debug");
            ProcessPssBytes = _androidDebug.CallStatic<long>("getPss") * 1024;
            ProcessPssAvailable = ProcessPssBytes > 0;
#else
            ProcessPssBytes = 0;
            ProcessPssAvailable = false;
#endif
        }

        public void Dispose()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            _androidDebug?.Dispose();
            _androidDebug = null;
#endif
            _nextProcessMemorySampleTime = 0;
            ProcessPssBytes = 0;
            ProcessPssAvailable = false;
        }

        public string DeviceToString()
        {
            int duraSeconds = (int)(Time.realtimeSinceStartup - AwakeTime);
            int curBatteryLevel = SystemInfo.batteryLevel < 0 ? 100 : (int)(SystemInfo.batteryLevel * 100);

            sb.Clear();
            sb.AppendLine($" 硬件&软件 (运行时长: {duraSeconds.FormatTimeString()})");
            sb.AppendLine($" 操作系统: {SystemInfo.operatingSystem}");
            sb.AppendLine($" CPU: {SystemInfo.processorType}  {SystemInfo.processorFrequency}MHz");
            sb.AppendLine($" GPU: {SystemInfo.graphicsDeviceName}");
            sb.AppendLine($" 核心数: {SystemInfo.processorCount} 系统内存容量: {SystemInfo.systemMemorySize}MB  图形内存容量: {SystemInfo.graphicsMemorySize}MB");
            sb.AppendLine($" 进程 PSS: {(ProcessPssAvailable ? ProcessPssBytes.FormatByte() : "N/A")}");
            sb.AppendLine($" 图形版本: {SystemInfo.graphicsDeviceVersion} 着色器级别: {SystemInfo.graphicsShaderLevel}");
            sb.AppendLine($" 耗电量（当前/初始): {curBatteryLevel} / {(int)StartBatteryLevel}");
            sb.AppendLine($" 设备uid: {SystemInfo.deviceUniqueIdentifier}");
            return sb.ToString();  
        }
    }
}
