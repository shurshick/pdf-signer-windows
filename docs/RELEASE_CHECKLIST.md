# Release Checklist

## Build

- Build `src\PdfSignerWindows\PdfSignerWindows.csproj` in Release configuration.
- Build and run `tests\PdfSignerWindows.Tests`.
- Confirm the app still targets `.NET Framework 4.8`.
- Confirm Windows 7/8/10/11 support assumptions remain unchanged.

## Artifacts

The GitHub Actions workflow must create:

- `pdf-signer-windows-<version>-portable.zip`
- `pdf-signer-windows-<version>-setup.exe`
- `SHA256SUMS.txt`

The workflow must verify:

- portable ZIP exists;
- setup EXE exists;
- checksum file exists;
- ZIP contains `PdfSignerWindows.exe`;
- ZIP contains `PdfSignerWindows.exe.config`;
- ZIP contains required DLL files.

## Release

- Tag diagnostic builds as prerelease when appropriate.
- Update release notes in `docs/releases/`.
- Update `CHANGELOG.md`.
- Update `RELEASE_NOTES.md`.
- Confirm the release page contains all artifacts and checksums.
