# Release Notes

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
