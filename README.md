# PDF Signer Windows

Настольное приложение для Windows 7 SP1, 8.1, 10 и 11 для подписания PDF через CryptoPro CSP/CAdESCOM, создания видимого синего штампа подписи и проверки PDF/.sig/.p7s.

Это отдельный Windows-проект семейства `shurshick/pdf-signer`. Он не заменяет и не смешивается с Linux-репозиторием.

[Скачать 0.9.0](https://github.com/shurshick/pdf-signer-windows/releases/tag/v0.9.0) · [Изменения / Release notes](docs/releases/v0.9.0.md) · [Проверки и ограничения](docs/WINDOWS_AUDIT.md)

## Возможности

- пакетное добавление PDF, удаление выбранных файлов, очистка списка, drag & drop, Delete и Ctrl+A;
- компактный список сертификатов Windows с владельцем, организацией, сроком, закрытым ключом и предупреждениями;
- подпись PDF через CryptoPro CAdESCOM;
- режим открепленной подписи `.sig`: PDF получает только видимый штамп, подпись создается отдельным файлом;
- сохранение результата в указанную папку или рядом с исходным PDF;
- редактор штампа с русским интерфейсом, предпросмотром, координатами X/Y, ручным перетаскиванием, сбросом позиции и логотипом PNG/JPG;
- умное размещение штампа: приложение ищет стандартную область без пересечения с текстовыми блоками страницы;
- ГOСТ-ориентированные профили штампа: минимальный, стандартный, подробный;
- проверка подписи PDF, `.sig`, `.p7s`, отчеты TXT/HTML и копирование отчета;
- диагностика CryptoPro/CAdESCOM и безопасный лог `%LOCALAPPDATA%\PDF Signer Windows\logs\app.log`;
- экспорт и импорт настроек JSON;
- GitHub Actions собирает portable ZIP, NSIS setup EXE и `SHA256SUMS.txt`.

## Требования

- Windows 7 SP1, Windows 8.1, Windows 10 или Windows 11;
- .NET Framework 4.8;
- CryptoPro CSP и CAdESCOM;
- сертификат подписи с доступным закрытым ключом в хранилище Windows.

CryptoPro CSP, сертификаты и ключевые контейнеры не входят в поставку.

## Документация

- [Проверка подписи](docs/SIGNATURE_VERIFICATION.md)
- [Редактор штампа](docs/STAMP_EDITOR.md)
- [Профили штампа](docs/STAMP_PROFILES.md)
- [Умное размещение штампа](docs/SMART_STAMP_PLACEMENT.md)
- [UI v0.8.0](docs/UI_POLISH.md)
- [Локализация](docs/LOCALIZATION_GUIDE.md)
- [Экспорт и импорт настроек](docs/SETTINGS_EXPORT_IMPORT.md)
- [Диагностика CryptoPro](docs/CRYPTOPRO_DIAGNOSTICS.md)
- [Checklist релиза](docs/RELEASE_CHECKLIST.md)

## Сборка

На Windows с Visual Studio Build Tools:

```powershell
msbuild src\PdfSignerWindows\PdfSignerWindows.csproj /restore /p:Configuration=Release
```

Тесты:

```powershell
msbuild tests\PdfSignerWindows.Tests\PdfSignerWindows.Tests.csproj /restore /p:Configuration=Release
tests\PdfSignerWindows.Tests\bin\Release\net48\PdfSignerWindows.Tests.exe
```

## Release Artifacts

Релизный workflow публикует:

- `pdf-signer-windows-<version>-portable.zip`;
- `pdf-signer-windows-<version>-setup.exe`;
- `SHA256SUMS.txt`.

ZIP должен содержать основной EXE, `.config`, `itextsharp.dll` и `BouncyCastle.Cryptography.dll`.

## Автор

Copyright (c) 2026 Александр Коваленко.

Контакт: `shurshick@bk.ru`

---

Desktop PDF signing and visible stamp tool for Windows 7 SP1, 8.1, 10, and 11 with CryptoPro CSP/CAdESCOM.

The app supports batch PDF signing, detached `.sig` signatures, Russian UI, signature verification reports, CryptoPro diagnostics, smart visible stamp placement, manual stamp positioning, stamp logos, JSON settings export/import, portable ZIP, NSIS installer, and SHA-256 release checksums.

## License

AGPL-3.0-or-later. The project uses iTextSharp 5, which is AGPL/commercial licensed.
