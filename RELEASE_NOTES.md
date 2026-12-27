# Release Notes

## v0.9.0

[Описание релиза на русском и английском / Release notes](docs/releases/v0.9.0.md)

## v0.8.1

Maintenance release after the v0.8.0 UI polish prerelease.

### Changed

- The certificate selection area is taller and easier to read.
- Certificate grid headers and status values now follow the selected UI language.
- The About dialog now shows the current copyright owner and contact email.
- Application and installer metadata now use the current publisher name.

### Compatibility

- Still targets .NET Framework 4.8.
- Keeps Windows 7 SP1, 8.1, 10, and 11 support.
- Keeps WinForms, CryptoPro CAdESCOM, iTextSharp 5, and NSIS.
- Does not change the PDF/CAdES signing flow.

## v0.8.0-ui-polish-smart-placement

Prerelease focused on UI polish, smarter stamp placement, stamp logos, and settings transfer.

### Added

- Larger PDF work area with summary, tooltip for long paths, Delete/Ctrl+A support, removal, clearing, and double-click file location opening.
- Compact certificate list with private-key and certificate status columns.
- Smart stamp placement that checks text rectangles and chooses a free standard position when possible.
- Manual stamp positioning in preview with X/Y values in points and millimeters.
- Stamp logo support for PNG/JPG, scale control, preview, and safe handling of missing or oversized files.
- JSON settings export/import for signing, verification, current stamp profile, and placement settings.
- Localization checks and Russian UI cleanup for stamp editor enum values.
- 77 automated tests.

### Changed

- Main window action area now uses a thin progress strip above evenly distributed buttons.
- Stamp editor stores the new `autoPlace`, `logoPath`, and `logoScalePercent` profile fields.
- README and docs now describe the current app instead of the early MVP.

### Compatibility

- Still targets .NET Framework 4.8.
- Keeps Windows 7 SP1, 8.1, 10, and 11 support.
- Keeps WinForms, CryptoPro CAdESCOM, iTextSharp 5, and NSIS.
- Does not change the core PDF/CAdES signing flow.

## v0.7.0-verification-stamp-editor

Prerelease focused on signature verification and visible stamp customization.

### Added

- Signature verification for PDF, `.sig`, and `.p7s`.
- TXT and HTML verification reports.
- Optional verification after signing.
- Drag & drop for signing and verification inputs.
- Stamp editor with live preview.
- GOST-oriented visual stamp presets and mandatory fields.
- Stamp readability validation with wrapping and font-size floor.
- JSON stamp profiles and built-in GOST minimal, standard, and detailed profiles.
- Persistent settings for stamp and verification options.

### Compatibility

- Still targets .NET Framework 4.8.
- Keeps Windows 7, 8.1, 10, and 11 support.
- Keeps the existing PDF signing flow.

## v0.5.0-diagnostics

Diagnostic prerelease focused on CryptoPro/CAdESCOM supportability and release quality.

### Added

- Diagnostics window.
- CryptoPro/CAdESCOM checks.
- Certificate suitability report.
- Sanitized app logging.
- Friendly error messages.
- Test runner.
- SHA256 checksums for release artifacts.

### Compatibility

- Still targets .NET Framework 4.8.
- Keeps Windows 7, 8, 10, and 11 support.
- Does not change the core PDF signing flow.
