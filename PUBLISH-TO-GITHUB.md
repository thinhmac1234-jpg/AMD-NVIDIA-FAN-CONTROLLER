# AMD/NVIDIA FAN CONTROLLER

This repository contains the maintained source tree. Build outputs and legacy SpeedFan binaries are excluded because redistribution permission has not been established.

## Build on Windows

1. Install .NET 8 SDK and Windows PowerShell.
2. Run build.bat from repository root.
3. The script downloads official PawnIO Setup 2.2.0 and verifies SHA-256.

## Development status

The SuperIO implementation still contains legacy SpeedFan interop and therefore requires a replacement backend or separately obtained, appropriately licensed engine before fan-control can be considered self-contained. Native Windows build and hardware validation have not been run in this environment.
