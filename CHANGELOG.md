# Changelog

## v0.7.0-verification-stamp-editor

- Added signature verification mode for PDF, `.sig`, and `.p7s`.
- Added verification reports with TXT/HTML export and clipboard copy.
- Added optional post-signing verification.
- Added drag & drop handling for PDF, SIG, and P7S files.
- Added stamp editor with page, position, size, opacity, and content settings.
- Updated visible stamp presets and mandatory fields for ГОСТ Р 7.0.97-2025-oriented readability.
- Added stamp readability validation and JSON profile fields for millimeter sizes and font limits.
- Added live stamp preview and JSON stamp profiles.
- Added persistent stamp and verification settings.
- Expanded automated tests from 9 to 46 scenarios.

## v0.5.0-diagnostics

- Added CryptoPro/CAdESCOM diagnostics with `OK`, `WARNING`, and `ERROR` results.
- Added Diagnostics window with run, copy, save, and open logs actions.
- Added sanitized application logging under `%LOCALAPPDATA%\PDF Signer Windows\logs\app.log`.
- Added friendly error mapping for common CryptoPro, COM, certificate, PDF, and file errors.
- Added lightweight test runner for diagnostics, errors, logging, and release checks.
- Added `SHA256SUMS.txt` creation and artifact verification to GitHub Actions.
- Added CryptoPro diagnostics, troubleshooting, and release checklist documentation.

## v0.4.1

- Made the visible stamp transparent.
- Added application and installer icon.
- Improved certificate list height.
- Registered uninstaller in Windows Programs and Features.
