# Редактор штампа / Stamp Editor

## Русский

Редактор штампа позволяет настроить видимый штамп подписи без изменения логики криптографической подписи.

Доступные настройки:

- шаблон: ГОСТ минимальный, ГОСТ стандартный, ГОСТ подробный, пользовательский;
- страницы: первая, последняя, все страницы, указанная страница;
- положение: сверху слева, сверху справа, снизу слева, снизу справа, пользовательская позиция;
- размер: 70x25 мм, 90x35 мм, 120x45 мм или пользовательский не меньше 60x20 мм;
- размер шрифта и минимальный размер шрифта;
- прозрачность: от 0 до 100%;
- состав текста: обязательные поля ГОСТ, организация, должность, ИНН, СНИЛС, отпечаток, издатель, причина, пользовательский текст.

Preview обновляется сразу после изменения настроек. Штамп остается синим и прозрачным: белая подложка не добавляется. Если текст не помещается в выбранный размер, preview показывает предупреждение.

![Редактор штампа](screenshots/stamp-editor.png)
![Preview штампа](screenshots/stamp-preview.png)

## English

The stamp editor configures the visible signature stamp while keeping the cryptographic signing flow unchanged.

It supports GOST-oriented templates, page selection, position, size in millimeters, opacity, and text fields. The preview updates immediately and warns when the stamp may be unreadable.
