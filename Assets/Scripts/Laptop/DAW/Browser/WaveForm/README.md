# WaveForm

Отображение волновой формы и позиции предпрослушивания.

Навигация [К родительской папке](../README.md) · [К общему указателю](../../../../README.md)

## Скрипты

- [WaveformCursorUI.cs](WaveformCursorUI.cs) — Показывает позицию воспроизведения сэмпла.
- [WaveformDisplayUI.cs](WaveformDisplayUI.cs) — Строит текстуру волновой формы по данным клипа.

## Как работает

После загрузки предпрослушивания BrowserPlayingSample публикует клип. WaveformDisplayUI читает данные и рисует пики, WaveformCursorUI отслеживает позицию AudioSource. Для длинных клипов пики оцениваются по выборке.
