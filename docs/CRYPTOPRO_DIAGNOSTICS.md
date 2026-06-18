# CryptoPro Diagnostics

PDF Signer Windows includes a diagnostics window for checking the local CryptoPro/CAdESCOM environment without exposing secrets.

## Checks

The diagnostics report marks every check as `OK`, `WARNING`, or `ERROR`.

- CAdESCOM COM objects: checks `CAdESCOM.CadesSignedData`, `CAdESCOM.CPSigner`, and `CAdESCOM.Store`.
- CryptoPro CSP: checks common registry keys and installation paths.
- User certificates: reads personal certificate stores for the current user and local machine.
- Private keys: reports whether certificates have an associated private key.
- Validity dates: reports expired and not-yet-valid certificates.
- Signing suitability: checks validity, private key availability, and key usage.

## Report Contents

The report contains:

- application version;
- report generation time;
- diagnostic results;
- certificate subject, issuer, short thumbprint, store, validity dates, private-key presence, and signing suitability;
- errors encountered while reading local state.

The report does not include PIN codes, passwords, private keys, key containers, or certificate bodies.

## Logs

Diagnostics activity is logged to:

```text
%LOCALAPPDATA%\PDF Signer Windows\logs\app.log
```

The log is sanitized before writing. Do not paste PIN codes or private information into issue reports.
