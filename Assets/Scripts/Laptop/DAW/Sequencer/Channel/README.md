# Channel

Настройки выбранного канала и элементы управления параметрами.

Навигация [К родительской папке](../README.md) · [К общему указателю](../../../../README.md)

## Подсистемы

- [RootLogic](RootLogic/README.md) — Преобразование MIDI-нот и управление выбором корневой ноты.

## Скрипты

- [ChannelSettingsUI.cs](ChannelSettingsUI.cs) — Показывает настройки выбранной дорожки.
- [ChannelWaveformUI.cs](ChannelWaveformUI.cs) — Отображает форму сигнала канала.
- [UIKnob.cs](UIKnob.cs) — Обрабатывает ввод регулятора канала.
- [UINumberScroller.cs](UINumberScroller.cs) — Позволяет менять числовое значение прокруткой.
- [Sample Envelope](SampleEnvelope_README.md) — Огибающие семпла, режимы FULL/GATE и устройство окна.

## Как работает

ChannelSettingsUI связывает выбранную дорожку с регуляторами. Изменения параметров передаются в TrackRow и далее аудиоплееру.
