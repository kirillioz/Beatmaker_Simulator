# UI

Клавиатура, панель инструментов и меню редактора нот.

Навигация [К родительской папке](../README.md) · [К общему указателю](../../../../README.md)

## Скрипты

- [NoteMatrixToolbarUI.cs](NoteMatrixToolbarUI.cs) — Передаёт команды панели редактора нот.
- [NoteMatrixUI.cs](NoteMatrixUI.cs) — Открывает редактор нот для выбранной дорожки.
- [PianoKeyboardUI.cs](PianoKeyboardUI.cs) — Отображает клавиатуру редактора нот.
- [ScaleMenuUI.cs](ScaleMenuUI.cs) — Управляет меню музыкального лада.
- [SnapMenuUI.cs](SnapMenuUI.cs) — Управляет меню привязки к сетке.
- [NoteGridGraphic.cs](NoteGridGraphic.cs) — Собирает линии сетки в UI-меш.
- [NoteGridInput.cs](NoteGridInput.cs) — Передаёт клики и перетаскивания на сетке.
- [NotePropertyEditor.cs](NotePropertyEditor.cs) — Редактирует VELO, панораму и точную высоту нот.

## Как работает

Панели передают команды редактору нот. ScaleMenuUI и SnapMenuUI отвечают за выбор лада и привязки, PianoKeyboardUI показывает клавиатуру.
