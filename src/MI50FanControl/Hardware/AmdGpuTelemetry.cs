using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using MI50FanControl.Services;

namespace MI50FanControl.Hardware
{
    public class AmdGpuTelemetryData
    {
        public bool IsAvailable { get; set; }
        public string GpuName { get; set; } = "GPU not detected";
        public GpuVendor Vendor { get; set; } = GpuVendor.Unknown;
        public float CoreTemperature { get; set; }
        public float MemoryTemperature { get; set; }
        public float GpuClockMhz { get; set; }
        public float VramClockMhz { get; set; }
        public float GpuActivityPercent { get; set; }
    }

    public class AmdGpuTelemetry : IDisposable
    {
        private const string AtiAdlDll = "atiadlxx.dll";

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr ADL_Main_Memory_AllocDelegate(int size);
        private static IntPtr ADL_Main_Memory_Alloc(int size) => Marshal.AllocHGlobal(size);
        private static readonly ADL_Main_Memory_AllocDelegate AllocCallback = ADL_Main_Memory_Alloc;

        [DllImport(AtiAdlDll, CallingConvention = CallingConvention.Cdecl)]
        private static extern int ADL2_Main_Control_Create(ADL_Main_Memory_AllocDelegate callback, int enumConnectedAdapters, out IntPtr context);

        [DllImport(AtiAdlDll, CallingConvention = CallingConvention.Cdecl)]
        private static extern int ADL2_Main_Control_Destroy(IntPtr context);

        [DllImport(AtiAdlDll, CallingConvention = CallingConvention.Cdecl)]
        private static extern int ADL2_Adapter_NumberOfAdapters_Get(IntPtr context, out int numAdapters);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
        private struct ADLAdapterInfo
        {
            public int Size;
            public int AdapterIndex;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
            public string UDID;
            public int BusNumber;
            public int DeviceNumber;
            public int FunctionNumber;
            public int VendorID;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
            public string AdapterName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
            public string DisplayName;
            public int Present;
            public int Exist;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
            public string DriverPath;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
            public string DriverPathExt;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
            public string PNPString;
            public int OSDisplayIndex;
        }

        [DllImport(AtiAdlDll, CallingConvention = CallingConvention.Cdecl)]
        private static extern int ADL2_Adapter_AdapterInfo_Get(IntPtr context, IntPtr info, int inputSize);

        [StructLayout(LayoutKind.Sequential)]
        private struct ADLPMLogStartInput
        {
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 256)]
            public ushort[] usSensors;
            public uint ulSampleRate;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 256)]
            public int[] iReserved;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct ADLPMLogStartOutput
        {
            public IntPtr pLoggingAddress;
        }

        [DllImport(AtiAdlDll, CallingConvention = CallingConvention.Cdecl)]
        private static extern int ADL2_Device_PMLog_Device_Create(IntPtr context, int adapterIndex, out uint device);

        [DllImport(AtiAdlDll, CallingConvention = CallingConvention.Cdecl)]
        private static extern int ADL2_Device_PMLog_Device_Destroy(IntPtr context, uint device);

        [DllImport(AtiAdlDll, CallingConvention = CallingConvention.Cdecl)]
        private static extern int ADL2_Adapter_PMLog_Start(IntPtr context, int adapterIndex, ref ADLPMLogStartInput pPMLogStartInput, out ADLPMLogStartOutput pPMLogStartOutput, uint device);

        [DllImport(AtiAdlDll, CallingConvention = CallingConvention.Cdecl)]
        private static extern int ADL2_Adapter_PMLog_Stop(IntPtr context, int adapterIndex, uint device);

        [DllImport(AtiAdlDll, CallingConvention = CallingConvention.Cdecl)]
        private static extern int ADL2_New_QueryPMLogData_Get(IntPtr context, int adapterIndex, IntPtr pPMLogDataOutput);

        [StructLayout(LayoutKind.Sequential)]
        public struct ADLFanSpeedValue
        {
            public int iSize;
            public int iSpeedType;
            public int iFanSpeed;
            public int iFlags;
        }

        [DllImport(AtiAdlDll, CallingConvention = CallingConvention.Cdecl)]
        private static extern int ADL2_Overdrive5_FanSpeed_Set(IntPtr context, int adapterIndex, int thermalControllerIndex, ref ADLFanSpeedValue fanSpeedValue);

        [DllImport(AtiAdlDll, CallingConvention = CallingConvention.Cdecl)]
        private static extern int ADL2_Overdrive5_FanSpeedToDefault_Set(IntPtr context, int adapterIndex, int thermalControllerIndex);

        private readonly NvidiaGpuTelemetryProvider _nvidiaProvider = new();
        private IntPtr _context = IntPtr.Zero;
        private int _adapterIndex = -1;
        private uint _device = 0;
        private IntPtr _pLoggingAddress = IntPtr.Zero;
        private IntPtr _pQueryBuffer = IntPtr.Zero;
        private bool _isInitialized = false;
        private string _adapterName = "GPU not detected";
        private IReadOnlyList<GpuAdapterInfo> _detectedGpus = Array.Empty<GpuAdapterInfo>();
        private GpuVendor _detectedGpuVendor = GpuVendor.Unknown;

        private float _lastValidCore = 0;
        private float _lastValidMem = 0;

        public bool IsInitialized => _isInitialized || _nvidiaProvider.IsInitialized;
        public string GpuName => _adapterName;
        public int AdapterIndex => _adapterIndex;
        public GpuVendor DetectedGpuVendor => _detectedGpuVendor;
        public IReadOnlyList<GpuAdapterInfo> DetectedGpus => _detectedGpus;
        public bool IsGpuDetected => _detectedGpus.Count > 0 || _adapterIndex >= 0;

        public bool Initialize()
        {
            // Enumerate both vendors independently of vendor-specific telemetry APIs.
            _detectedGpus = GpuAdapterDetector.Detect(out string? detectionError);
            if (_detectedGpus.Count > 0)
            {
                LogService.Instance.Success(
                    "GPU Detection",
                    $"Phát hiện {_detectedGpus.Count} GPU AMD/NVIDIA: {string.Join(", ", GetDetectedGpuNames())}");
            }
            else if (!string.IsNullOrWhiteSpace(detectionError))
            {
                LogService.Instance.Warn("GPU Detection", $"Không thể truy vấn danh sách GPU qua WMI: {detectionError}");
            }

            // NVIDIA is initialized independently from ADL. This is essential on
            // NVIDIA-only systems where atiadlxx.dll is not installed.
            GpuAdapterInfo? nvidiaGpu = null;
            foreach (GpuAdapterInfo gpu in _detectedGpus)
            {
                if (gpu.Vendor == GpuVendor.Nvidia)
                {
                    nvidiaGpu = gpu;
                    break;
                }
            }

            if (nvidiaGpu != null)
            {
                if (_nvidiaProvider.Initialize(nvidiaGpu.Name))
                {
                    _adapterName = _nvidiaProvider.GpuName;
                    _detectedGpuVendor = GpuVendor.Nvidia;
                    LogService.Instance.Success("GPU Telemetry", $"Đã kích hoạt NVIDIA telemetry cho {_adapterName}.");
                    return true;
                }

                LogService.Instance.Warn(
                    "GPU Telemetry",
                    $"Đã nhận diện {nvidiaGpu.Name} nhưng không khởi tạo được NVAPI telemetry. Sẽ thử AMD nếu máy có GPU AMD.");
            }

            // Keep the original AMD ADL path unchanged for AMD-only systems and
            // as a fallback on dual-vendor systems if NVAPI cannot initialize.
            bool hasAmdGpu = false;
            foreach (GpuAdapterInfo gpu in _detectedGpus)
            {
                if (gpu.Vendor == GpuVendor.Amd)
                {
                    hasAmdGpu = true;
                    break;
                }
            }

            if (!hasAmdGpu)
            {
                // Still probe ADL: WMI can omit an adapter on some hybrid/legacy
                // driver configurations even though ADL can enumerate it.
                LogService.Instance.Debug("GPU Detection", "Không thấy AMD qua WMI; vẫn thử khởi tạo ADL để giữ tương thích các cấu hình cũ.");
            }

            SelectFallbackGpuIdentity();
            LogService.Instance.Hardware("AMD ADL", "Khởi tạo telemetry AMD (atiadlxx.dll)...");

            try
            {
                int ret = ADL2_Main_Control_Create(AllocCallback, 1, out _context);
                if (ret != 0 || _context == IntPtr.Zero)
                {
                    LogService.Instance.Warn("AMD ADL", $"Không khởi tạo được ADL (mã {ret}). Vẫn giữ thông tin nhận diện GPU từ Windows.");
                    SelectFallbackGpuIdentity();
                    return false;
                }

                int numAdapters = 0;
                ADL2_Adapter_NumberOfAdapters_Get(_context, out numAdapters);
                if (numAdapters <= 0)
                {
                    SelectFallbackGpuIdentity();
                    return false;
                }

                int adapterInfoSize = Marshal.SizeOf(typeof(ADLAdapterInfo));
                IntPtr ptr = Marshal.AllocHGlobal(adapterInfoSize * numAdapters);
                try
                {
                    for (int i = 0; i < numAdapters; i++)
                    {
                        Marshal.WriteInt32(new IntPtr(ptr.ToInt64() + i * adapterInfoSize), adapterInfoSize);
                    }

                    int infoStatus = ADL2_Adapter_AdapterInfo_Get(_context, ptr, adapterInfoSize * numAdapters);
                    if (infoStatus != 0)
                    {
                        LogService.Instance.Warn("AMD ADL", $"Không đọc được AdapterInfo (mã {infoStatus}).");
                        SelectFallbackGpuIdentity();
                        return false;
                    }

                    for (int i = 0; i < numAdapters; i++)
                    {
                        ADLAdapterInfo info = Marshal.PtrToStructure<ADLAdapterInfo>(new IntPtr(ptr.ToInt64() + i * adapterInfoSize));
                        if (info.Exist == 0)
                            continue;

                        if (info.VendorID != 0x1002 &&
                            (string.IsNullOrEmpty(info.AdapterName) || !info.AdapterName.Contains("Radeon", StringComparison.OrdinalIgnoreCase)))
                            continue;

                        _adapterIndex = info.AdapterIndex;
                        _adapterName = string.IsNullOrWhiteSpace(info.AdapterName) ? "AMD GPU" : info.AdapterName;
                        _detectedGpuVendor = GpuVendor.Amd;
                        LogService.Instance.Success("AMD ADL", $"Đã khớp GPU: '{_adapterName}' tại Index {_adapterIndex}");
                        break;
                    }
                }
                finally
                {
                    Marshal.FreeHGlobal(ptr);
                }

                if (_adapterIndex < 0)
                {
                    SelectFallbackGpuIdentity();
                    return false;
                }

                _detectedGpuVendor = GpuVendor.Amd;

                // Allocate buffer for ADL2_New_QueryPMLogData_Get.
                _pQueryBuffer = Marshal.AllocHGlobal(4096);
                Marshal.WriteInt32(_pQueryBuffer, 0, 4096);

                int rDev = ADL2_Device_PMLog_Device_Create(_context, _adapterIndex, out _device);
                if (rDev == 0)
                {
                    ADLPMLogStartInput startInput = new ADLPMLogStartInput
                    {
                        usSensors = new ushort[256],
                        ulSampleRate = 500,
                        iReserved = new int[256]
                    };
                    for (int sensor = 0; sensor < 256; sensor++)
                        startInput.usSensors[sensor] = (ushort)sensor;

                    ADL2_Adapter_PMLog_Start(_context, _adapterIndex, ref startInput, out ADLPMLogStartOutput startOutput, _device);
                    _pLoggingAddress = startOutput.pLoggingAddress;
                }

                _isInitialized = true;
                LogService.Instance.Success("AMD ADL", "AMD ADL Telemetry Engine đã sẵn sàng.");
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn("AMD ADL", $"Không thể khởi tạo telemetry AMD: {ex.Message}");
                SelectFallbackGpuIdentity();
                return false;
            }
        }

        private IEnumerable<string> GetDetectedGpuNames()
        {
            foreach (GpuAdapterInfo gpu in _detectedGpus)
                yield return $"{gpu.VendorName} {gpu.Name}";
        }

        private void SelectFallbackGpuIdentity()
        {
            // Preserve the existing AMD ADL telemetry path when it succeeds.
            // If ADL is absent (for example, an NVIDIA-only PC), expose the first
            // NVIDIA adapter name to the current UI. No NVIDIA telemetry/control is implied.
            GpuAdapterInfo? selected = null;
            foreach (GpuAdapterInfo gpu in _detectedGpus)
            {
                if (gpu.Vendor == GpuVendor.Nvidia)
                {
                    selected = gpu;
                    break;
                }
            }

            if (selected == null)
            {
                foreach (GpuAdapterInfo gpu in _detectedGpus)
                {
                    if (gpu.Vendor == GpuVendor.Amd)
                    {
                        selected = gpu;
                        break;
                    }
                }
            }

            if (selected != null)
            {
                _adapterName = selected.Name;
                _detectedGpuVendor = selected.Vendor;
            }
            else if (_adapterIndex < 0)
            {
                _adapterName = "GPU not detected";
                _detectedGpuVendor = GpuVendor.Unknown;
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct ADLTemperature
        {
            public int iSize;
            public int iTemperature;
        }

        [DllImport(AtiAdlDll, CallingConvention = CallingConvention.Cdecl)]
        private static extern int ADL2_Overdrive5_Temperature_Get(IntPtr context, int adapterIndex, int thermalControllerIndex, out ADLTemperature temperature);

        [DllImport(AtiAdlDll, CallingConvention = CallingConvention.Cdecl)]
        private static extern int ADL2_Overdrive6_Temperature_Get(IntPtr context, int adapterIndex, out int temperature);

        public AmdGpuTelemetryData ReadTelemetry()
        {
            if (_nvidiaProvider.IsInitialized)
                return _nvidiaProvider.ReadTelemetry();

            var data = new AmdGpuTelemetryData
            {
                GpuName = _adapterName,
                Vendor = _detectedGpuVendor,
                IsAvailable = _isInitialized && _context != IntPtr.Zero
            };

            if (!data.IsAvailable) return data;

            try
            {
                int rawCore = 0;
                int rawMem = 0;
                int rawGfxClock = 0;
                int rawMemClock = 0;
                int rawActivity = 0;

                // Query live sensor buffer via PMLog
                if (_pQueryBuffer != IntPtr.Zero)
                {
                    Marshal.WriteInt32(_pQueryBuffer, 0, 4096);
                    int qRet = ADL2_New_QueryPMLogData_Get(_context, _adapterIndex, _pQueryBuffer);
                    if (qRet == 0)
                    {
                        rawGfxClock = Marshal.ReadInt32(_pQueryBuffer, 8 + 1 * 8); // PMLOG_CLK_GFXCLK
                        rawMemClock = Marshal.ReadInt32(_pQueryBuffer, 8 + 2 * 8); // PMLOG_CLK_MEMCLK
                        rawCore = Marshal.ReadInt32(_pQueryBuffer, 8 + 8 * 8);     // PMLOG_TEMPERATURE_EDGE (GPU Temp)
                        rawMem = Marshal.ReadInt32(_pQueryBuffer, 8 + 9 * 8);      // PMLOG_TEMPERATURE_MEM (HBM Temp)
                        rawActivity = Marshal.ReadInt32(_pQueryBuffer, 8 + 21 * 8); // PMLOG_INFO_ACTIVITY_GFX
                    }
                }

                // Fallback to PMLog Shared Address if Query returned 0
                if (rawCore == 0 && _pLoggingAddress != IntPtr.Zero)
                {
                    rawGfxClock = Marshal.ReadInt32(_pLoggingAddress, 8 + 1 * 8);
                    rawMemClock = Marshal.ReadInt32(_pLoggingAddress, 8 + 2 * 8);
                    rawCore = Marshal.ReadInt32(_pLoggingAddress, 8 + 8 * 8);
                    rawMem = Marshal.ReadInt32(_pLoggingAddress, 8 + 9 * 8);
                    rawActivity = Marshal.ReadInt32(_pLoggingAddress, 8 + 21 * 8);
                }

                // Fallback 1: ADL2_Overdrive6_Temperature_Get
                if (rawCore <= 0 && _context != IntPtr.Zero && _adapterIndex >= 0)
                {
                    try
                    {
                        int od6Ret = ADL2_Overdrive6_Temperature_Get(_context, _adapterIndex, out int od6Temp);
                        if (od6Ret == 0 && od6Temp > 0)
                        {
                            rawCore = od6Temp > 1000 ? (od6Temp / 1000) : od6Temp;
                        }
                    }
                    catch { }
                }

                // Fallback 2: ADL2_Overdrive5_Temperature_Get
                if (rawCore <= 0 && _context != IntPtr.Zero && _adapterIndex >= 0)
                {
                    try
                    {
                        var od5Temp = new ADLTemperature { iSize = Marshal.SizeOf(typeof(ADLTemperature)) };
                        int od5Ret = ADL2_Overdrive5_Temperature_Get(_context, _adapterIndex, 0, out od5Temp);
                        if (od5Ret == 0 && od5Temp.iTemperature > 0)
                        {
                            rawCore = od5Temp.iTemperature > 1000 ? (od5Temp.iTemperature / 1000) : od5Temp.iTemperature;
                        }
                    }
                    catch { }
                }

                // 1. Chuẩn hóa nhiệt độ Core GPU
                float coreTemp = (rawCore >= 15 && rawCore <= 120) ? rawCore : _lastValidCore;
                if (coreTemp > 0) _lastValidCore = coreTemp;

                float memTemp = (rawMem >= 15 && rawMem <= 120) ? rawMem : _lastValidMem;
                if (memTemp > 0) _lastValidMem = memTemp;

                data.CoreTemperature = coreTemp;
                data.MemoryTemperature = memTemp;
                data.GpuClockMhz = Math.Clamp(rawGfxClock, 0, 3000);
                data.VramClockMhz = Math.Clamp(rawMemClock, 0, 3000);
                data.GpuActivityPercent = Math.Clamp(rawActivity, 0, 100);
            }
            catch (Exception ex)
            {
                LogService.Instance.Debug("AMD ADL", $"ReadTelemetry error: {ex.Message}");
                data.IsAvailable = false;
            }

            return data;
        }

        public bool SetGpuFanSpeedPercent(float percent)
        {
            if (_context == IntPtr.Zero || _adapterIndex < 0) return false;

            try
            {
                var fanSpeed = new ADLFanSpeedValue
                {
                    iSize = Marshal.SizeOf(typeof(ADLFanSpeedValue)),
                    iSpeedType = 1,
                    iFanSpeed = (int)Math.Clamp(percent, 0f, 100f),
                    iFlags = 1
                };

                int ret = ADL2_Overdrive5_FanSpeed_Set(_context, _adapterIndex, 0, ref fanSpeed);
                return ret == 0;
            }
            catch
            {
                return false;
            }
        }

        public void RestoreGpuFanDefault()
        {
            if (_context == IntPtr.Zero || _adapterIndex < 0) return;
            try
            {
                ADL2_Overdrive5_FanSpeedToDefault_Set(_context, _adapterIndex, 0);
            }
            catch { }
        }

        public void Dispose()
        {
            RestoreGpuFanDefault();
            _nvidiaProvider.Dispose();

            if (_pQueryBuffer != IntPtr.Zero)
            {
                try { Marshal.FreeHGlobal(_pQueryBuffer); } catch { }
                _pQueryBuffer = IntPtr.Zero;
            }

            if (_isInitialized && _context != IntPtr.Zero)
            {
                try
                {
                    if (_adapterIndex >= 0 && _device != 0)
                    {
                        ADL2_Adapter_PMLog_Stop(_context, _adapterIndex, _device);
                        ADL2_Device_PMLog_Device_Destroy(_context, _device);
                    }
                }
                catch { }

                try
                {
                    ADL2_Main_Control_Destroy(_context);
                }
                catch { }

                _context = IntPtr.Zero;
                _isInitialized = false;
            }
        }
    }
}