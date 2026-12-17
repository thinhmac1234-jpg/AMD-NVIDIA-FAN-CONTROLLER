using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using Microsoft.Win32;

namespace MI50FanControl.Installer
{
    internal enum PawnIoInstallResult
    {
        AlreadyInstalled,
        Installed,
        RestartRequired
    }

    /// <summary>
    /// Ensures the official PawnIO kernel driver is installed before the app
    /// starts its LibreHardwareMonitor / SuperIO access path.
    /// The installer EXE is embedded unchanged and verified before execution.
    /// </summary>
    internal static class PawnIoInstallerService
    {
        private const string ResourceName = "MI50FanControl.Installer.PawnIO_setup.exe";
        private const string UninstallKeyPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\PawnIO";
        private const string ExpectedSha256 = "1F519A22E47187F70A1379A48CA604981C4FCF694F4E65B734AAA74A9FBA3032";
        private const int SuccessExitCode = 0;
        private const int SuccessRebootRequiredExitCode = 3010;
        private const int InstallerTimeoutMilliseconds = 180000;
        private static readonly Version MinimumSupportedVersion = new Version(2, 0);

        public static PawnIoInstallResult EnsureInstalled()
        {
            Version? currentVersion = GetInstalledVersion();
            if (currentVersion != null && currentVersion >= MinimumSupportedVersion)
            {
                Debug.WriteLine($"[PawnIO] Existing installation found: {currentVersion}.");
                return PawnIoInstallResult.AlreadyInstalled;
            }

            string installerPath = Path.Combine(
                Path.GetTempPath(),
                $"PawnIO_setup_{Guid.NewGuid():N}.exe");

            try
            {
                ExtractEmbeddedInstaller(installerPath);
                VerifyInstallerHash(installerPath);

                var startInfo = new ProcessStartInfo
                {
                    FileName = installerPath,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WorkingDirectory = Path.GetDirectoryName(installerPath) ?? Path.GetTempPath()
                };
                startInfo.ArgumentList.Add("-install");
                startInfo.ArgumentList.Add("-silent");

                Debug.WriteLine("[PawnIO] Starting official PawnIO Setup 2.2.0...");
                using Process process = Process.Start(startInfo)
                    ?? throw new InvalidOperationException("Windows could not start PawnIO_setup.exe.");

                if (!process.WaitForExit(InstallerTimeoutMilliseconds))
                {
                    try { process.Kill(entireProcessTree: true); } catch { }
                    throw new TimeoutException("PawnIO installation exceeded the 3-minute timeout.");
                }

                int exitCode = process.ExitCode;
                if (exitCode == SuccessRebootRequiredExitCode)
                {
                    Debug.WriteLine("[PawnIO] Setup completed and Windows reports that a restart is required.");
                    return PawnIoInstallResult.RestartRequired;
                }

                if (exitCode != SuccessExitCode)
                {
                    throw new InvalidOperationException(
                        $"PawnIO Setup failed with exit code {exitCode} (0x{exitCode:X8}). " +
                        "Run the installer again as Administrator or install PawnIO manually.");
                }

                Version? installedVersion = GetInstalledVersion();
                if (installedVersion == null || installedVersion < MinimumSupportedVersion)
                {
                    throw new InvalidOperationException(
                        "PawnIO Setup returned success, but Windows did not report PawnIO 2.0 or newer " +
                        "in the installed-program registry. The hardware access driver may not have been installed.");
                }

                Debug.WriteLine($"[PawnIO] Installation verified: {installedVersion}.");
                return PawnIoInstallResult.Installed;
            }
            finally
            {
                try
                {
                    if (File.Exists(installerPath))
                        File.Delete(installerPath);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"[PawnIO] Could not remove temporary setup file: {ex.Message}");
                }
            }
        }

        private static void ExtractEmbeddedInstaller(string destinationPath)
        {
            Assembly assembly = Assembly.GetExecutingAssembly();
            using Stream? resource = assembly.GetManifestResourceStream(ResourceName);
            if (resource == null)
            {
                throw new InvalidOperationException(
                    "PawnIO Setup is not embedded in this installer. " +
                    "Build the release with build.bat while an Internet connection is available; " +
                    "the script downloads and verifies the official PawnIO 2.2.0 installer.");
            }

            using var output = new FileStream(destinationPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            resource.CopyTo(output);
            output.Flush(flushToDisk: true);
        }

        private static void VerifyInstallerHash(string installerPath)
        {
            using FileStream stream = File.OpenRead(installerPath);
            byte[] digest = SHA256.HashData(stream);
            string actualHash = Convert.ToHexString(digest);
            if (!string.Equals(actualHash, ExpectedSha256, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException(
                    "The embedded PawnIO installer failed its SHA-256 verification. " +
                    $"Expected {ExpectedSha256}, got {actualHash}. Installation was cancelled.");
            }
        }

        private static Version? GetInstalledVersion()
        {
            Version? version64 = ReadInstalledVersion(RegistryView.Registry64);
            if (version64 != null)
                return version64;

            return ReadInstalledVersion(RegistryView.Registry32);
        }

        private static Version? ReadInstalledVersion(RegistryView view)
        {
            try
            {
                using RegistryKey baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view);
                using RegistryKey? uninstallKey = baseKey.OpenSubKey(UninstallKeyPath, writable: false);
                string? displayVersion = uninstallKey?.GetValue("DisplayVersion")?.ToString();
                return Version.TryParse(displayVersion, out Version? parsed) ? parsed : null;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is System.Security.SecurityException)
            {
                Debug.WriteLine($"[PawnIO] Registry read failed ({view}): {ex.Message}");
                return null;
            }
        }
    }
}