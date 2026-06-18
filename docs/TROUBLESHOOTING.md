# Troubleshooting

## CryptoPro CAdESCOM Is Not Installed

Open `Diagnostics` and run the report. If CAdESCOM COM objects are missing, install or repair CryptoPro CAdESCOM and CryptoPro CSP.

## CryptoPro CSP Is Not Detected

Install CryptoPro CSP for Windows and confirm it appears in the standard Windows programs list. Then restart PDF Signer Windows and run diagnostics again.

## No Certificates Are Listed

Install a signing certificate into the Windows personal certificate store:

- `CurrentUser\My`
- or `LocalMachine\My`

Then press `Refresh` in the certificate list.

## Certificate Is Expired Or Not Yet Valid

PDF Signer Windows hides expired and not-yet-valid certificates from the signing list. Use a currently valid signing certificate.

## Private Key Is Missing

The certificate must have an accessible private key. Reinstall the certificate with its key container or check token access.

## Access To Private Key Is Denied

Check token availability, key-container permissions, CryptoPro UI prompts, and PIN entry. The app does not log PIN values.

## Wrong PIN Or Cancelled PIN Prompt

Retry signing and enter the PIN again. If the token is locked, follow the token vendor's recovery procedure.

## PDF Read Or Write Error

Make sure the PDF is not damaged, encrypted, opened by another application, or located in a read-only folder. Also check that the output folder is writable.

## Logs

Use `Diagnostics` -> `Open logs folder` to open:

```text
%LOCALAPPDATA%\PDF Signer Windows\logs
```

Attach `app.log` to bug reports only after checking that it does not contain private information.
