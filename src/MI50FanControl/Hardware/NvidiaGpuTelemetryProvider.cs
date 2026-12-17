using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using MI50FanControl.Services;

namespace MI50FanControl.Hardware
{
    /// <summary>
    /// NVIDIA telemetry provider backed by the NVAPI functions shipped with the
    /// installed NVIDIA display driver. This provider reads telemetry only; the
    /// existing fan curve continues to drive motherboard fan headers through
    /// SuperIoHardwareManager.
    /// </summary>
    internal sealed class NvidiaGpuTelemetryProvider : IDisposable
    {
        private const string NvApiLibrary64 = "nvapi64.dll";
        private const string NvApiLibrary32 = "nvapi.dll";
        private const int NvApiOk = 0;
        private const uint MaxPhysicalGpus = 64;
        private const uint ThermalTargetAll = 15;
        private const int ThermalTargetGpu = 1;
        private const int ThermalTargetMemory = 2;
        private const int GraphicsClockDomain = 0;
        private const int MemoryClockDomain = 4;
        private const int MaxThermalSensors = 3;
        private const int MaxPublicClockDomains = 32;
        private const int MaxGpuUtilizations = 8;

        // Stable NVAPI QueryInterface IDs.
        private const uint IdInitialize = 0x0150E828;
        private const uint IdUnload = 0xD22BDD7E;
        private const uint IdEnumPhysicalGpus = 0xE5AC921F;
        private const uint IdGpuGetFullName = 0xCEEE8E9F;
        private const uint IdGpuGetThermalSettings = 0xE3640A56;
        private const uint IdGpuGetAllClockFrequencies = 0xDCB616C3;
        private const uint IdGpuGetDynamicPstatesInfoEx = 0x60DED2ED;

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr NvApiQueryInterfaceDelegate(uint interfaceId);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int NvApiInitializeDelegate();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int NvApiUnloadDelegate();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int NvApiEnumPhysicalGpusDelegate(IntPtr gpuHandles, out uint gpuCount);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
        private delegate int NvApiGpuGetFullNameDelegate(IntPtr gpuHandle, StringBuilder name);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int NvApiGpuGetThermalSettingsDelegate(
            IntPtr gpuHandle,
            uint sensorIndex,
            ref NvGpuThermalSettingsV2 settings);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int NvApiGpuGetAllClockFrequenciesDelegate(
            IntPtr gpuHandle,
            ref NvGpuClockFrequenciesV2 frequencies);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int NvApiGpuGetDynamicPstatesInfoExDelegate(
            IntPtr gpuHandle,
            ref NvGpuDynamicPstatesInfoEx info);

        [StructLayout(LayoutKind.Sequential)]
        private struct NvGpuThermalSensorV2
        {
            public int Controller;
            public int DefaultMinTemp;
            public int DefaultMaxTemp;
            public int CurrentTemp;
            public int Target;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NvGpuThermalSettingsV2
        {
            public uint Version;
            public uint Count;

            [MarshalAs(UnmanagedType.ByValArray, SizeConst = MaxThermalSensors)]
            public NvGpuThermalSensorV2[] Sensors;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NvGpuClockDomain
        {
            // Bit 0 of Flags is bIsPresent; remaining bits are reserved.
            public uint Flags;
            public uint FrequencyKHz;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NvGpuClockFrequenciesV2
        {
            public uint Version;
            // NV_GPU_CLOCK_FREQUENCIES_CLOCK_TYPE_CURRENT_FREQ = 0; reserved bits stay zero.
            public uint ClockTypeAndReserved;

            [MarshalAs(UnmanagedType.ByValArray, SizeConst = MaxPublicClockDomains)]
            public NvGpuClockDomain[] Domains;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NvGpuUtilizationDomain
        {
            // Bit 0 is bIsPresent; remaining bits are reserved.
            public uint Flags;
            public uint Percentage;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NvGpuDynamicPstatesInfoEx
        {
            public uint Version;
            public uint Flags;

            [MarshalAs(UnmanagedType.ByValArray, SizeConst = MaxGpuUtilizations)]
            public NvGpuUtilizationDomain[] Utilization;
        }

        private IntPtr _nativeLibrary;
        private IntPtr _gpuHandle;
        private bool _nvApiInitialized;
        private string _gpuName = "NVIDIA GPU";

        private NvApiUnloadDelegate? _unload;
        private NvApiGpuGetThermalSettingsDelegate? _getThermalSettings;
        private NvApiGpuGetAllClockFrequenciesDelegate? _getClockFrequencies;
        private NvApiGpuGetDynamicPstatesInfoExDelegate? _getDynamicPstates;

        public bool IsInitialized => _nvApiInitialized && _gpuHandle != IntPtr.Zero;
        public string GpuName => _gpuName;

        public bool Initialize(string preferredGpuName)
        {
            if (IsInitialized)
                return true;

            try
            {
                // Load NVAPI from the Windows system directory first. This avoids
                // accidentally picking up a same-named DLL from the application folder.
                string libraryName = Environment.Is64BitProcess ? NvApiLibrary64 : NvApiLibrary32;
                string systemLibraryPath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.System),
                    libraryName);

                if (!NativeLibrary.TryLoad(systemLibraryPath, out _nativeLibrary) &&
                    !NativeLibrary.TryLoad(libraryName, out _nativeLibrary))
                {
                    LogService.Instance.Warn("NVIDIA NVAPI", $"Không tìm thấy {libraryName}. Hãy cài driver NVIDIA chính thức.");
                    return false;
                }

                if (!NativeLibrary.TryGetExport(_nativeLibrary, "nvapi_QueryInterface", out IntPtr queryAddress))
                {
                    LogService.Instance.Warn("NVIDIA NVAPI", "Driver NVIDIA không cung cấp export nvapi_QueryInterface.");
                    ReleaseNativeLibrary();
                    return false;
                }

                var query = Marshal.GetDelegateForFunctionPointer<NvApiQueryInterfaceDelegate>(queryAddress);
                var initialize = Resolve<NvApiInitializeDelegate>(query, IdInitialize);
                _unload = Resolve<NvApiUnloadDelegate>(query, IdUnload);
                var enumerate = Resolve<NvApiEnumPhysicalGpusDelegate>(query, IdEnumPhysicalGpus);
                var getFullName = Resolve<NvApiGpuGetFullNameDelegate>(query, IdGpuGetFullName);
                _getThermalSettings = Resolve<NvApiGpuGetThermalSettingsDelegate>(query, IdGpuGetThermalSettings);
                _getClockFrequencies = Resolve<NvApiGpuGetAllClockFrequenciesDelegate>(query, IdGpuGetAllClockFrequencies);
                _getDynamicPstates = Resolve<NvApiGpuGetDynamicPstatesInfoExDelegate>(query, IdGpuGetDynamicPstatesInfoEx);

                if (initialize == null || enumerate == null || getFullName == null)
                {
                    LogService.Instance.Warn("NVIDIA NVAPI", "Thiếu một hoặc nhiều NVAPI interface bắt buộc.");
                    ReleaseNativeLibrary();
                    return false;
                }

                int initStatus = initialize();
                if (initStatus != NvApiOk)
                {
                    LogService.Instance.Warn("NVIDIA NVAPI", $"NvAPI_Initialize thất bại: {initStatus}.");
                    ReleaseNativeLibrary();
                    return false;
                }
                _nvApiInitialized = true;

                IntPtr handlesBuffer = Marshal.AllocHGlobal(IntPtr.Size * (int)MaxPhysicalGpus);
                try
                {
                    for (int i = 0; i < (int)MaxPhysicalGpus; i++)
                        Marshal.WriteIntPtr(handlesBuffer, i * IntPtr.Size, IntPtr.Zero);

                    int enumStatus = enumerate(handlesBuffer, out uint gpuCount);
                    if (enumStatus != NvApiOk || gpuCount == 0)
                    {
                        LogService.Instance.Warn("NVIDIA NVAPI", $"Không liệt kê được GPU NVIDIA (status {enumStatus}, count {gpuCount}).");
                        ReleaseNativeLibrary();
                        return false;
                    }

                    IntPtr fallbackHandle = IntPtr.Zero;
                    string fallbackName = string.Empty;
                    string wanted = NormalizeGpuName(preferredGpuName);

                    uint limit = Math.Min(gpuCount, MaxPhysicalGpus);
                    for (int i = 0; i < limit; i++)
                    {
                        IntPtr handle = Marshal.ReadIntPtr(handlesBuffer, i * IntPtr.Size);
                        if (handle == IntPtr.Zero)
                            continue;

                        var nameBuffer = new StringBuilder(64);
                        int nameStatus = getFullName(handle, nameBuffer);
                        string candidateName = nameStatus == NvApiOk ? nameBuffer.ToString().Trim() : string.Empty;

                        if (fallbackHandle == IntPtr.Zero)
                        {
                            fallbackHandle = handle;
                            fallbackName = candidateName;
                        }

                        if (!string.IsNullOrWhiteSpace(wanted) &&
                            !string.IsNullOrWhiteSpace(candidateName) &&
                            (NormalizeGpuName(candidateName).Contains(wanted, StringComparison.OrdinalIgnoreCase) ||
                             wanted.Contains(NormalizeGpuName(candidateName), StringComparison.OrdinalIgnoreCase)))
                        {
                            _gpuHandle = handle;
                            _gpuName = candidateName;
                            break;
                        }
                    }

                    if (_gpuHandle == IntPtr.Zero)
                    {
                        _gpuHandle = fallbackHandle;
                        _gpuName = string.IsNullOrWhiteSpace(fallbackName) ? preferredGpuName : fallbackName;
                    }
                }
                finally
                {
                    Marshal.FreeHGlobal(handlesBuffer);
                }

                if (_gpuHandle == IntPtr.Zero)
                {
                    LogService.Instance.Warn("NVIDIA NVAPI", "Không tìm được physical GPU handle hợp lệ.");
                    ReleaseNativeLibrary();
                    return false;
                }

                LogService.Instance.Success("NVIDIA NVAPI", $"Đã kết nối telemetry: {_gpuName}.");
                if (_getThermalSettings == null)
                    LogService.Instance.Warn("NVIDIA NVAPI", "Driver không cung cấp API nhiệt độ NVAPI.");
                if (_getClockFrequencies == null)
                    LogService.Instance.Warn("NVIDIA NVAPI", "Driver không cung cấp API xung nhịp NVAPI.");
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn("NVIDIA NVAPI", $"Khởi tạo NVIDIA telemetry thất bại: {ex.Message}");
                ReleaseNativeLibrary();
                return false;
            }
        }

        public AmdGpuTelemetryData ReadTelemetry()
        {
            var data = new AmdGpuTelemetryData
            {
                GpuName = _gpuName,
                Vendor = GpuVendor.Nvidia,
                IsAvailable = IsInitialized
            };

            if (!IsInitialized)
            {
                data.IsAvailable = false;
                return data;
            }

            try
            {
                if (_getThermalSettings != null)
                {
                    var thermal = new NvGpuThermalSettingsV2
                    {
                        Version = MakeVersion(68, 2),
                        Sensors = new NvGpuThermalSensorV2[MaxThermalSensors]
                    };

                    int status = _getThermalSettings(_gpuHandle, ThermalTargetAll, ref thermal);
                    if (status != NvApiOk)
                    {
                        // Older NVIDIA drivers may expose the V1 thermal structure only.
                        thermal.Version = MakeVersion(68, 1);
                        status = _getThermalSettings(_gpuHandle, ThermalTargetAll, ref thermal);
                    }
                    if (status == NvApiOk)
                    {
                        int count = (int)Math.Min(thermal.Count, (uint)MaxThermalSensors);
                        for (int i = 0; i < count; i++)
                        {
                            NvGpuThermalSensorV2 sensor = thermal.Sensors[i];
                            if (sensor.CurrentTemp < 1 || sensor.CurrentTemp > 125)
                                continue;

                            if (sensor.Target == ThermalTargetGpu)
                                data.CoreTemperature = sensor.CurrentTemp;
                            else if (sensor.Target == ThermalTargetMemory)
                                data.MemoryTemperature = sensor.CurrentTemp;
                        }
                    }
                    else
                    {
                        LogService.Instance.Debug("NVIDIA NVAPI", $"GetThermalSettings trả về {status}.");
                    }
                }

                if (_getClockFrequencies != null)
                {
                    var clocks = new NvGpuClockFrequenciesV2
                    {
                        Version = MakeVersion(264, 3),
                        ClockTypeAndReserved = 0,
                        Domains = new NvGpuClockDomain[MaxPublicClockDomains]
                    };

                    int status = _getClockFrequencies(_gpuHandle, ref clocks);
                    if (status != NvApiOk)
                    {
                        // V2/V1 use the same layout; retry versions supported by older drivers.
                        clocks.Version = MakeVersion(264, 2);
                        status = _getClockFrequencies(_gpuHandle, ref clocks);
                    }
                    if (status != NvApiOk)
                    {
                        clocks.Version = MakeVersion(264, 1);
                        status = _getClockFrequencies(_gpuHandle, ref clocks);
                    }
                    if (status == NvApiOk)
                    {
                        if ((clocks.Domains[GraphicsClockDomain].Flags & 1u) != 0)
                            data.GpuClockMhz = clocks.Domains[GraphicsClockDomain].FrequencyKHz / 1000f;
                        if ((clocks.Domains[MemoryClockDomain].Flags & 1u) != 0)
                            data.VramClockMhz = clocks.Domains[MemoryClockDomain].FrequencyKHz / 1000f;
                    }
                    else
                    {
                        LogService.Instance.Debug("NVIDIA NVAPI", $"GetAllClockFrequencies trả về {status}.");
                    }
                }

                if (_getDynamicPstates != null)
                {
                    var utilization = new NvGpuDynamicPstatesInfoEx
                    {
                        Version = MakeVersion(72, 1),
                        Utilization = new NvGpuUtilizationDomain[MaxGpuUtilizations]
                    };

                    int status = _getDynamicPstates(_gpuHandle, ref utilization);
                    if (status == NvApiOk && utilization.Utilization.Length > 0 &&
                        (utilization.Utilization[0].Flags & 1u) != 0)
                    {
                        data.GpuActivityPercent = Math.Clamp(utilization.Utilization[0].Percentage, 0u, 100u);
                    }
                }

                // IsAvailable means that the GPU provider is alive. The fan curve
                // separately requires a valid temperature before changing PWM.
                data.IsAvailable = true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Debug("NVIDIA NVAPI", $"ReadTelemetry error: {ex.Message}");
                data.IsAvailable = data.CoreTemperature > 0 || data.GpuClockMhz > 0 || data.VramClockMhz > 0;
            }

            return data;
        }

        private static uint MakeVersion(int structureSize, int version)
        {
            return ((uint)version << 16) | (uint)(structureSize & 0xFFFF);
        }

        private static T? Resolve<T>(NvApiQueryInterfaceDelegate query, uint interfaceId) where T : Delegate
        {
            IntPtr address = query(interfaceId);
            return address == IntPtr.Zero ? null : Marshal.GetDelegateForFunctionPointer<T>(address);
        }

        private static string NormalizeGpuName(string? name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return string.Empty;

            return name.Trim()
                .Replace("NVIDIA", string.Empty, StringComparison.OrdinalIgnoreCase)
                .Replace("GeForce", string.Empty, StringComparison.OrdinalIgnoreCase)
                .Replace(" ", string.Empty, StringComparison.Ordinal)
                .Replace("(", string.Empty, StringComparison.Ordinal)
                .Replace(")", string.Empty, StringComparison.Ordinal);
        }

        private void ReleaseNativeLibrary()
        {
            if (_nvApiInitialized)
            {
                try { _unload?.Invoke(); }
                catch { }
            }

            _nvApiInitialized = false;
            _gpuHandle = IntPtr.Zero;
            _unload = null;
            _getThermalSettings = null;
            _getClockFrequencies = null;
            _getDynamicPstates = null;

            if (_nativeLibrary != IntPtr.Zero)
            {
                try { NativeLibrary.Free(_nativeLibrary); }
                catch { }
                _nativeLibrary = IntPtr.Zero;
            }
        }

        public void Dispose()
        {
            ReleaseNativeLibrary();
        }
    }
}