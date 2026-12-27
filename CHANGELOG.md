# Changelog

## v0.9.0

- Updated desktop UI and stamp preview, verification of all signed revisions and detached output, certificate selection, settings, installer and artifact checks.

## v0.8.1

- Increased the certificate selection area in the main window so several certificates remain visible.
- Localized certificate grid headers and status values instead of hard-coded Russian-only strings.
- Added current copyright owner and contact email to application metadata and the About dialog.
- Fixed package metadata publisher name for the NSIS installer.

## v0.8.0-ui-polish-smart-placement

- Updated the main window layout: larger PDF list, compact certificate grid, thin full-width progress row, evenly distributed action buttons.
- Added PDF list summary with file count and total size, multi-select removal, Delete, Ctrl+A, horizontal scroll, full-path tooltip, and double-click file location opening.
- Added localized enum names in the stamp editor instead of raw English enum values.
- Added smart stamp placement based on iTextSharp text block rectangles and standard fallback positions.
- Added manual stamp placement in preview, X/Y coordinates in PDF points and millimeters, and reset position action.
- Added PNG/JPG logo support in the stamp and preview, with scale setting and 1 MB safety limit.
- Added settings export/import as JSON with damaged JSON protection.
- Expanded tests from 46 to 77 scenarios.
- Updated README, release notes, and documentation for stamp placement, UI polish, localization, and settings transfer.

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
