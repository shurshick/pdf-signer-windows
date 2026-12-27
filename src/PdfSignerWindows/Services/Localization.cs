using System.Globalization;

namespace PdfSignerWindows.Services
{
    public sealed class Localization
    {
        private readonly bool _ru;

        public Localization()
        {
            _ru = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ru";
        }

        public string NoSuitableCertificate => _ru ? "Нет действующих сертификатов для подписи. Запустите диагностику." : "No signing certificates available. Run diagnostics.";
        public string Options => _ru ? "Параметры подписи" : "Signing options";
        public string StampOverflow => _ru ? "Штамп или текст не помещается. Измените размер штампа или состав полей." : "The stamp or text does not fit. Adjust the stamp size or fields.";
        public string AddForVerification => _ru ? "Добавить файлы" : "Add files";
        public string AppTitle { get { return _ru ? "PDF Signer Windows" : "PDF Signer Windows"; } }
        public string Files { get { return _ru ? "PDF-файлы" : "PDF files"; } }
        public string AddFiles { get { return _ru ? "Добавить PDF" : "Add PDFs"; } }
        public string RemoveFile { get { return _ru ? "Убрать" : "Remove"; } }
        public string ClearFiles { get { return _ru ? "Очистить" : "Clear"; } }
        public string Certificates { get { return _ru ? "Сертификаты" : "Certificates"; } }
        public string CertificateOwner { get { return _ru ? "Владелец" : "Owner"; } }
        public string CertificateOrganization { get { return _ru ? "Организация" : "Organization"; } }
        public string CertificateValidTo { get { return _ru ? "Действует до" : "Valid to"; } }
        public string CertificatePrivateKey { get { return _ru ? "Ключ" : "Key"; } }
        public string CertificateStatus { get { return _ru ? "Статус" : "Status"; } }
        public string PrivateKeyPresent { get { return _ru ? "Есть" : "Yes"; } }
        public string PrivateKeyMissing { get { return _ru ? "Нет" : "No"; } }
        public string CertificateExpired { get { return _ru ? "Просрочен" : "Expired"; } }
        public string CertificateNotYetValid { get { return _ru ? "Еще не действует" : "Not yet valid"; } }
        public string CertificateNoPrivateKey { get { return _ru ? "Нет закрытого ключа" : "No private key"; } }
        public string CertificateReady { get { return _ru ? "Готов" : "Ready"; } }
        public string Refresh { get { return _ru ? "Обновить" : "Refresh"; } }
        public string OutputFolder { get { return _ru ? "Папка результата" : "Output folder"; } }
        public string Browse { get { return _ru ? "Выбрать" : "Browse"; } }
        public string Reason { get { return _ru ? "Назначение подписи" : "Signing reason"; } }
        public string DetachedSignature { get { return _ru ? "Откреплённая подпись (.sig)" : "Create detached .sig signature"; } }
        public string SaveNextToSource { get { return _ru ? "Сохранить рядом с PDF" : "Save next to source PDF"; } }
        public string DefaultReason { get { return _ru ? "Подписано в PDF Signer Windows" : "Signed with PDF Signer Windows"; } }
        public string Sign { get { return _ru ? "Подписать" : "Sign"; } }
        public string About { get { return _ru ? "О приложении" : "About"; } }
        public string Diagnostics { get { return _ru ? "Диагностика" : "Diagnostics"; } }
        public string DiagnosticsTitle { get { return _ru ? "Диагностика CryptoPro" : "CryptoPro Diagnostics"; } }
        public string RunDiagnostics { get { return _ru ? "Запустить диагностику" : "Run diagnostics"; } }
        public string CopyReport { get { return _ru ? "Копировать" : "Copy report"; } }
        public string SaveReport { get { return _ru ? "Сохранить отчет" : "Save report"; } }
        public string OpenLogsFolder { get { return _ru ? "Открыть папку логов" : "Open logs folder"; } }
        public string DiagnosticsRunning { get { return _ru ? "Диагностика выполняется..." : "Diagnostics are running..."; } }
        public string AboutTitle { get { return _ru ? "О приложении" : "About"; } }
        public string VersionLabel { get { return _ru ? "Версия" : "Version"; } }
        public string ContactLabel { get { return _ru ? "Контакт" : "Contact"; } }
        public string CheckUpdates { get { return _ru ? "Проверить обновление" : "Check for updates"; } }
        public string CheckingUpdates { get { return _ru ? "Проверка обновлений..." : "Checking for updates..."; } }
        public string NoUpdates { get { return _ru ? "Установлена последняя версия." : "You are using the latest version."; } }
        public string UpdateCheckFailed { get { return _ru ? "Не удалось проверить обновления" : "Update check failed"; } }
        public string Ready { get { return _ru ? "Готово" : "Ready"; } }
        public string LoadingCertificates { get { return _ru ? "Загрузка сертификатов..." : "Loading certificates..."; } }
        public string NoFiles { get { return _ru ? "Добавьте хотя бы один PDF-файл." : "Add at least one PDF file."; } }
        public string FileSummary(int count, string size) { return _ru ? "Выбрано PDF: " + count + " | Общий размер: " + size : "Selected PDFs: " + count + " | Total size: " + size; }
        public string NoCertificate { get { return _ru ? "Выберите сертификат." : "Select a certificate."; } }
        public string Done { get { return _ru ? "Подписание завершено." : "Signing completed."; } }
        public string Failed { get { return _ru ? "Ошибка" : "Error"; } }
        public string CryptoProUnavailable { get { return _ru ? "CryptoPro CAdESCOM не найден. Проверьте установку CryptoPro CSP/CAdES." : "CryptoPro CAdESCOM was not found. Check CryptoPro CSP/CAdES installation."; } }
        public string SignedCount(int done, int total) { return _ru ? "Подписано " + done + " из " + total : "Signed " + done + " of " + total; }
        public string UpdateAvailable(string version) { return _ru ? "Доступна новая версия: " + version : "New version available: " + version; }
        public string UpdateAvailablePrompt(string version) { return _ru ? "Доступна новая версия " + version + ". Открыть страницу релиза для скачивания?" : "A new version " + version + " is available. Open the release page to download it?"; }
        public string SelectPdfFilter { get { return _ru ? "PDF-файлы (*.pdf)|*.pdf|Все файлы (*.*)|*.*" : "PDF files (*.pdf)|*.pdf|All files (*.*)|*.*"; } }
        public string SelectOutputFolder { get { return _ru ? "Выберите папку для подписанных PDF" : "Select output folder for signed PDFs"; } }
        public string TextFileFilter { get { return _ru ? "Текстовые файлы (*.txt)|*.txt|Все файлы (*.*)|*.*" : "Text files (*.txt)|*.txt|All files (*.*)|*.*"; } }
        public string VerifySignature { get { return _ru ? "Проверка подписи" : "Verify signature"; } }
        public string VerificationTitle { get { return _ru ? "Проверка подписи" : "Signature verification"; } }
        public string RunVerification { get { return _ru ? "Проверить" : "Verify"; } }
        public string ExportTxt { get { return _ru ? "TXT" : "TXT"; } }
        public string ExportHtml { get { return _ru ? "HTML" : "HTML"; } }
        public string VerificationFileFilter { get { return _ru ? "PDF/SIG/P7S (*.pdf;*.sig;*.p7s)|*.pdf;*.sig;*.p7s|Все файлы (*.*)|*.*" : "PDF/SIG/P7S (*.pdf;*.sig;*.p7s)|*.pdf;*.sig;*.p7s|All files (*.*)|*.*"; } }
        public string HtmlFileFilter { get { return _ru ? "HTML-файлы (*.html)|*.html|Все файлы (*.*)|*.*" : "HTML files (*.html)|*.html|All files (*.*)|*.*"; } }
        public string NoVerificationFiles { get { return _ru ? "Добавьте PDF, SIG или P7S для проверки." : "Add PDF, SIG or P7S files to verify."; } }
        public string VerifyAfterSigning { get { return _ru ? "Проверить после подписания" : "Verify signature after signing"; } }
        public string ExportSettings { get { return _ru ? "Экспорт настроек" : "Export settings"; } }
        public string ImportSettings { get { return _ru ? "Импорт настроек" : "Import settings"; } }
        public string SettingsExported { get { return _ru ? "Настройки экспортированы." : "Settings exported."; } }
        public string SettingsImported { get { return _ru ? "Настройки импортированы." : "Settings imported."; } }
        public string SettingsImportFailed { get { return _ru ? "Не удалось импортировать настройки. Текущие настройки не изменены." : "Settings import failed. Current settings were not changed."; } }
        public string StampEditor { get { return _ru ? "Редактор штампа" : "Stamp editor"; } }
        public string StampEditorTitle { get { return _ru ? "Редактор штампа" : "Stamp editor"; } }
        public string ZoomStamp => _ru ? "Увеличить штамп" : "Zoom into stamp";
        public string Preview { get { return _ru ? "Предварительный просмотр" : "Preview"; } }
        public string Cancel { get { return _ru ? "Отмена" : "Cancel"; } }
        public string BuiltInProfile { get { return _ru ? "Профиль" : "Profile"; } }
        public string LoadProfile { get { return _ru ? "Загрузить профиль" : "Load profile"; } }
        public string SaveProfile { get { return _ru ? "Сохранить профиль" : "Save profile"; } }
        public string ResetStampPosition { get { return _ru ? "Сбросить положение" : "Reset position"; } }
        public string StampTemplate { get { return _ru ? "Шаблон" : "Template"; } }
        public string StampPages { get { return _ru ? "Страницы" : "Pages"; } }
        public string SpecificPage { get { return _ru ? "Номер страницы" : "Page number"; } }
        public string StampPosition { get { return _ru ? "Положение" : "Position"; } }
        public string StampCoordinates { get { return _ru ? "Координаты" : "Coordinates"; } }
        public string StampSize { get { return _ru ? "Размер" : "Size"; } }
        public string Width { get { return _ru ? "Ширина" : "Width"; } }
        public string Height { get { return _ru ? "Высота" : "Height"; } }
        public string WidthMm { get { return _ru ? "Ширина, мм" : "Width, mm"; } }
        public string HeightMm { get { return _ru ? "Высота, мм" : "Height, mm"; } }
        public string FontSize { get { return _ru ? "Шрифт, pt" : "Font, pt"; } }
        public string MinFontSize { get { return _ru ? "Мин. шрифт, pt" : "Min font, pt"; } }
        public string Opacity { get { return _ru ? "Непрозрачность" : "Opacity"; } }
        public string AutoPlaceStamp { get { return _ru ? "Автоматически подобрать место штампа" : "Automatically place stamp"; } }
        public string IncludeOwner { get { return _ru ? "ФИО владельца" : "Owner name"; } }
        public string IncludeOrganization { get { return _ru ? "Организация" : "Organization"; } }
        public string IncludePosition { get { return _ru ? "Должность" : "Position"; } }
        public string IncludeInn { get { return _ru ? "ИНН" : "INN"; } }
        public string IncludeSnils { get { return _ru ? "СНИЛС" : "SNILS"; } }
        public string IncludeDate { get { return _ru ? "Дата на компьютере" : "Local date"; } }
        public string IncludeTime { get { return _ru ? "Время на компьютере" : "Local time"; } }
        public string IncludeSerial { get { return _ru ? "Серийный номер" : "Serial number"; } }
        public string IncludeThumbprint { get { return _ru ? "Отпечаток сертификата" : "Certificate thumbprint"; } }
        public string IncludeIssuer { get { return _ru ? "Издатель сертификата" : "Certificate issuer"; } }
        public string IncludeReason { get { return _ru ? "Причина подписи" : "Signing reason"; } }
        public string IncludeSigningDateTime { get { return _ru ? "Дата/время при метке времени" : "Date/time when timestamped"; } }
        public string IncludeCustomText { get { return _ru ? "Пользовательский текст" : "Custom text"; } }
        public string CustomText { get { return _ru ? "Текст" : "Text"; } }
        public string LogoPath { get { return _ru ? "Логотип" : "Logo"; } }
        public string LogoScale { get { return _ru ? "Масштаб логотипа, %" : "Logo scale, %"; } }
        public string ChooseLogo { get { return _ru ? "Выбрать" : "Choose"; } }
        public string RemoveLogo { get { return _ru ? "Удалить" : "Remove"; } }
        public string LogoTooLarge { get { return _ru ? "Файл логотипа больше 1 МБ." : "Logo file is larger than 1 MB."; } }
        public string LogoMissing { get { return _ru ? "Файл логотипа недоступен." : "Logo file is not available."; } }
        public string LogoFileFilter { get { return _ru ? "Изображения (*.png;*.jpg;*.jpeg)|*.png;*.jpg;*.jpeg|Все файлы (*.*)|*.*" : "Images (*.png;*.jpg;*.jpeg)|*.png;*.jpg;*.jpeg|All files (*.*)|*.*"; } }
        public string StampValidationTitle { get { return _ru ? "Проверка читаемости штампа" : "Stamp readability check"; } }
        public string ContinueSigningPrompt { get { return _ru ? "Продолжить подписание?" : "Continue signing?"; } }
        public string JsonFileFilter { get { return _ru ? "JSON-файлы (*.json)|*.json|Все файлы (*.*)|*.*" : "JSON files (*.json)|*.json|All files (*.*)|*.*"; } }
    }
}
