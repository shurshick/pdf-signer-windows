# Профили штампа / Stamp Profiles

## Русский

Профили штампа сохраняются в JSON. Их можно загрузить и сохранить из окна редактора штампа.

Встроенные профили:

- `Default` - стандартный штамп с владельцем, датой, временем, причиной и отпечатком сертификата;
- `Minimal` - компактный штамп без причины и отпечатка;
- `Corporate` - расширенный штамп с организацией, серийным номером и пользовательским текстом.

Настройки между запусками сохраняются в:

```text
%LOCALAPPDATA%\PDF Signer Windows\settings.json
```

Сохраняются:

- текущий профиль штампа;
- последний профиль;
- настройка проверки подписи после создания;
- параметры отображения проверки.

## English

Stamp profiles are JSON files. They can be saved and loaded from the stamp editor.

Built-in profiles are `Default`, `Minimal`, and `Corporate`. User settings are stored under `%LOCALAPPDATA%\PDF Signer Windows\settings.json`.
