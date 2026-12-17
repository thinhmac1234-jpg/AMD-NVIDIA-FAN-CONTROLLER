using System;
using System.Collections.Generic;
using System.Globalization;
using System.Management;

namespace MI50FanControl.Hardware
{
    public enum GpuVendor
    {
        Unknown = 0,
        Amd = 0x1002,
        Nvidia = 0x10DE
    }

    /// <summary>
    /// Basic identity information for an installed AMD or NVIDIA display adapter.
    /// This class only identifies hardware; it does not provide telemetry or fan control.
    /// </summary>
    public sealed class GpuAdapterInfo
    {
        public GpuVendor Vendor { get; }
        public string Name { get; }
        public string PnpDeviceId { get; }
        public ushort? DeviceId { get; }
        public uint? SubsystemId { get; }
        public string DriverVersion { get; }

        public string VendorName => Vendor switch
        {
            GpuVendor.Amd => "AMD",
            GpuVendor.Nvidia => "NVIDIA",
            _ => "Unknown"
        };

        internal GpuAdapterInfo(
            GpuVendor vendor,
            string name,
            string pnpDeviceId,
            ushort? deviceId,
            uint? subsystemId,
            string driverVersion)
        {
            Vendor = vendor;
            Name = name;
            PnpDeviceId = pnpDeviceId;
            DeviceId = deviceId;
            SubsystemId = subsystemId;
            DriverVersion = driverVersion;
        }

        public override string ToString() => Name;
    }

    /// <summary>
    /// Enumerates installed AMD and NVIDIA adapters through Windows PnP/WMI.
    /// Vendor IDs are taken from the PCI hardware ID where available, rather than
    /// relying only on the localized display name supplied by the driver.
    /// </summary>
    public static class GpuAdapterDetector
    {
        private const ushort AmdVendorId = 0x1002;
        private const ushort NvidiaVendorId = 0x10DE;

        public static IReadOnlyList<GpuAdapterInfo> Detect(out string? error)
        {
            var adapters = new List<GpuAdapterInfo>();
            error = null;

            try
            {
                using var searcher = new ManagementObjectSearcher(
                    "SELECT Name, PNPDeviceID, AdapterCompatibility, DriverVersion FROM Win32_VideoController");
                using var results = searcher.Get();

                foreach (ManagementObject item in results)
                {
                    using (item)
                    {
                        string name = ReadString(item, "Name");
                        string pnpDeviceId = ReadString(item, "PNPDeviceID");
                        string compatibility = ReadString(item, "AdapterCompatibility");
                        string driverVersion = ReadString(item, "DriverVersion");

                        GpuVendor vendor = ResolveVendor(pnpDeviceId, compatibility);
                        if (vendor == GpuVendor.Unknown)
                            continue;

                        ushort? deviceId = ReadHex16(pnpDeviceId, "DEV_");
                        uint? subsystemId = ReadHex32(pnpDeviceId, "SUBSYS_");

                        if (string.IsNullOrWhiteSpace(name))
                        {
                            string fallback = vendor == GpuVendor.Nvidia ? "NVIDIA GPU" : "AMD GPU";
                            name = deviceId.HasValue
                                ? $"{fallback} (Device 0x{deviceId.Value:X4})"
                                : fallback;
                        }

                        // WMI may expose the same PnP adapter more than once. Keep one entry per hardware ID.
                        bool duplicate = false;
                        foreach (GpuAdapterInfo existing in adapters)
                        {
                            if (!string.IsNullOrWhiteSpace(pnpDeviceId) &&
                                string.Equals(existing.PnpDeviceId, pnpDeviceId, StringComparison.OrdinalIgnoreCase))
                            {
                                duplicate = true;
                                break;
                            }
                        }

                        if (!duplicate)
                        {
                            adapters.Add(new GpuAdapterInfo(
                                vendor,
                                name.Trim(),
                                pnpDeviceId,
                                deviceId,
                                subsystemId,
                                driverVersion));
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                error = ex.Message;
            }

            return adapters.AsReadOnly();
        }

        private static GpuVendor ResolveVendor(string pnpDeviceId, string compatibility)
        {
            ushort? pciVendorId = ReadHex16(pnpDeviceId, "VEN_");
            if (pciVendorId == AmdVendorId)
                return GpuVendor.Amd;
            if (pciVendorId == NvidiaVendorId)
                return GpuVendor.Nvidia;

            // Compatibility fallback for systems where WMI does not provide a usable PnP ID.
            if (compatibility.IndexOf("NVIDIA", StringComparison.OrdinalIgnoreCase) >= 0)
                return GpuVendor.Nvidia;

            if (compatibility.IndexOf("AMD", StringComparison.OrdinalIgnoreCase) >= 0 ||
                compatibility.IndexOf("Advanced Micro Devices", StringComparison.OrdinalIgnoreCase) >= 0 ||
                compatibility.IndexOf("ATI Technologies", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return GpuVendor.Amd;
            }

            return GpuVendor.Unknown;
        }

        private static string ReadString(ManagementBaseObject item, string propertyName)
        {
            return item[propertyName]?.ToString()?.Trim() ?? string.Empty;
        }

        private static ushort? ReadHex16(string hardwareId, string token)
        {
            int start = hardwareId.IndexOf(token, StringComparison.OrdinalIgnoreCase);
            if (start < 0)
                return null;

            start += token.Length;
            if (start + 4 > hardwareId.Length)
                return null;

            return ushort.TryParse(
                hardwareId.Substring(start, 4),
                NumberStyles.HexNumber,
                CultureInfo.InvariantCulture,
                out ushort value)
                ? value
                : null;
        }

        private static uint? ReadHex32(string hardwareId, string token)
        {
            int start = hardwareId.IndexOf(token, StringComparison.OrdinalIgnoreCase);
            if (start < 0)
                return null;

            start += token.Length;
            if (start + 8 > hardwareId.Length)
                return null;

            return uint.TryParse(
                hardwareId.Substring(start, 8),
                NumberStyles.HexNumber,
                CultureInfo.InvariantCulture,
                out uint value)
                ? value
                : null;
        }
    }
}