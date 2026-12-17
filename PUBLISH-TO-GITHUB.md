# AMD/NVIDIA FAN CONTROLLER

This repository contains the maintained source tree. Build outputs (`bin/`, `obj/`, and `artifacts/`) and legacy SpeedFan binaries are excluded.

## Build on Windows

1. Install the .NET 8 SDK and Windows PowerShell.
2. Run `build.bat` from the repository root.
3. The script downloads the official PawnIO Setup 2.2.0 installer and verifies its SHA-256 before building.

## Important status

The legacy SpeedFan binary engine is not included because redistribution permission has not been established. The source still contains legacy SpeedFan interop and driver-service code, so the SuperIO fan-control path requires a replacement backend or a separately obtained, appropriately licensed engine before it can be considered self-contained. Do not claim a verified end-to-end build until tested on Windows with the required driver/runtime dependencies.