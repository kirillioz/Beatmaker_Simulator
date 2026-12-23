# Browser

Просмотр библиотеки сэмплов, предпрослушивание и перетаскивание.

Навигация [К родительской папке](../README.md) · [К общему указателю](../../../README.md)

## Подсистемы

- [WaveForm](WaveForm/README.md) — Отображение волновой формы и позиции предпрослушивания.

## Скрипты

- [BrowserFileSystemScanner.cs](BrowserFileSystemScanner.cs) — Сканирует библиотеку аудиофайлов в StreamingAssets.
- [BrowserItemUI.cs](BrowserItemUI.cs) — Отображает элемент библиотеки и обрабатывает перетаскивание.
- [BrowserNode.cs](BrowserNode.cs) — Хранит узел дерева библиотеки.
- [BrowserNodeType.cs](BrowserNodeType.cs) — Описывает тип узла библиотеки.
- [BrowserPlayingSample.cs](BrowserPlayingSample.cs) — Загружает и воспроизводит предпрослушивание.
- [BrowserScrollController.cs](BrowserScrollController.cs) — Управляет прокруткой библиотеки.
- [BrowserUI.cs](BrowserUI.cs) — Строит дерево библиотеки и обрабатывает выбор элементов.

## Проверка в Unity

Откройте DAW → Browser, выберите файл для прослушивания и перетащите его на дорожку.

## Как работает

BrowserUI получает дерево от BrowserFileSystemScanner. Нажатие на аудиофайл запускает BrowserPlayingSample; перетаскивание передаёт узел обработчику дорожки. Библиотека читается из StreamingAssets/Library при запуске.
