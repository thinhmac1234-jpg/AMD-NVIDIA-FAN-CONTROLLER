# Third-Party Notices

## PawnIO Setup 2.2.0

- Project: PawnIO / PawnIO Setup
- Author / publisher: namazso
- Official installer source: https://github.com/namazso/PawnIO.Setup/releases/tag/2.2.0
- Official installer asset: `PawnIO_setup.exe`
- Download URL: https://github.com/namazso/PawnIO.Setup/releases/download/2.2.0/PawnIO_setup.exe
- SHA-256: `1F519A22E47187F70A1379A48CA604981C4FCF694F4E65B734AAA74A9FBA3032`
- License text: [`LICENSES/PawnIO-GPL-2.0.txt`](LICENSES/PawnIO-GPL-2.0.txt)

The build script downloads the official installer and verifies its SHA-256 before embedding it in a locally built setup application.

## SpeedFan legacy backend

The source contains legacy interop code for the SpeedFan shared-memory protocol and Windows driver service. The corresponding SpeedFan binaries are intentionally not included in this repository because the supplied source package did not establish an explicit redistribution license or permission grant from Alfredo Milani Comparetti / Almico Software. Do not add or redistribute those binaries without documented permission.

## GPU vendor APIs

AMD ADL and NVIDIA NVAPI are loaded from the respective vendor display-driver installations. Their vendor-supplied runtime libraries are not redistributed by this repository.