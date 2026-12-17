<div align="center">

# AMD/NVIDIA FAN CONTROLLER

**Windows utility for AMD/NVIDIA GPU telemetry and motherboard fan control.**

</div>

This repository contains the maintained C# WPF source, installer, uninstaller, build scripts, localization, and documentation.

## Current development status

- AMD GPU telemetry uses AMD ADL supplied by the installed AMD display driver.
- NVIDIA GPU telemetry uses NVAPI supplied by the installed NVIDIA display driver.
- Motherboard monitoring and low-level SuperIO support are under development.
- Legacy SpeedFan executables and driver binaries are not included because redistribution permission has not been established.
- The existing SuperIO implementation still contains legacy SpeedFan interop. A replacement backend and physical Windows hardware validation remain outstanding.

## Build

Requirements: Windows 10/11 x64, .NET 8 SDK, and Windows PowerShell.

Run `build.bat` from the repository root. The build script downloads the official PawnIO Setup 2.2.0 installer and verifies its SHA-256 before embedding it in the setup application.

## License and third-party software

Project source is licensed under MIT. See [`THIRD-PARTY-NOTICES.md`](THIRD-PARTY-NOTICES.md) and `LICENSES/` for third-party notices. SpeedFan binaries are intentionally excluded from this public repository pending documented redistribution permission.
