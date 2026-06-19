# Профили штампа / Stamp Profiles

## v0.8.0

В профиль добавлены поля:

- `autoPlace` - автоматический подбор места штампа;
- `logoPath` - путь к логотипу PNG/JPG;
- `logoScalePercent` - масштаб логотипа в процентах.

Поля совместимы с существующими JSON-профилями: если их нет, используются значения по умолчанию.

## Русский

Профили штампа сохраняются в JSON. Их можно загрузить и сохранить из окна редактора штампа.

Встроенные профили:

- `ГОСТ минимальный` - 70x25 мм, только обязательные поля;
- `ГОСТ стандартный` - 90x35 мм, обязательные поля;
- `ГОСТ подробный` - 120x45 мм, обязательные и расширенные поля.

JSON-профиль хранит `templateName`, `widthMm`, `heightMm`, `pageMode`, `positionMode`, `customX`, `customY`, `fontSize`, `minFontSize`, `showOrganization`, `showPosition`, `showInn`, `showSnils`, `showThumbprint`, `showIssuer`, `showReason`, `showSigningDateTime` и `customText`.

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

Built-in profiles are `ГОСТ минимальный`, `ГОСТ стандартный`, and `ГОСТ подробный`. User settings are stored under `%LOCALAPPDATA%\PDF Signer Windows\settings.json`.
