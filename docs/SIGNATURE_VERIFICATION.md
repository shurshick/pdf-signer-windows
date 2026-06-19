# Проверка подписей / Signature Verification

## v0.8.0

Окно проверки остается отдельным режимом и не меняет логику подписания. В v0.8.0 основной фокус был на удобстве главного окна и редактора штампа; проверка PDF/.sig/.p7s, TXT/HTML-отчеты и проверка после подписания сохраняются без изменения форматов.

## Русский

PDF Signer Windows v0.7.0 добавляет режим "Проверка подписи".

Поддерживаются:

- PDF со встроенной подписью;
- внешние подписи `.sig`;
- контейнеры `.p7s`, если они доступны через установленный CAdESCOM.

Окно проверки показывает:

- общий статус `VALID`, `WARNING` или `INVALID`;
- сведения о файле;
- наличие подписи;
- корректность контейнера подписи;
- читаемость PDF;
- владельца, издателя, серийный номер и отпечаток сертификата;
- алгоритм подписи;
- срок действия сертификата;
- дату подписи;
- наличие штампа времени;
- статус цепочки сертификатов;
- предупреждения и ошибки.

![Проверка подписи](screenshots/signature-verification.png)

Для `.sig` и `.p7s` приложение пытается найти исходный PDF рядом с файлом подписи. Если исходный PDF не найден, отчет получает статус `WARNING`: контейнер можно прочитать, но полная проверка detached-подписи требует исходного содержимого.

После подписания можно включить настройку "Проверять подпись после создания". В этом режиме приложение сразу проверяет созданный PDF и показывает результат пользователю.

## English

PDF Signer Windows v0.7.0 adds the "Signature verification" mode.

Supported inputs:

- PDF files with embedded signatures;
- external `.sig` signatures;
- `.p7s` containers when supported by installed CAdESCOM.

The verification report includes status, file details, signature and certificate details, signing date, timestamp presence, certificate chain status, warnings, and errors.

For `.sig` and `.p7s`, the application tries to find the original PDF next to the signature file. If the original PDF is missing, the result is `WARNING` because a full detached verification requires the original content.
