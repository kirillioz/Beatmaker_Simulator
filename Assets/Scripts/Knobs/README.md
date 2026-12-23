# Knobs

Настройки аудиопараметров и swing через вращаемые регуляторы.

Навигация [К родительской папке](../README.md) · [К общему указателю](../README.md)

## Скрипты

- [SampleLengthKnob.cs](SampleLengthKnob.cs) — Меняет конечную границу воспроизведения сэмпла.
- [SampleOutKnob.cs](SampleOutKnob.cs) — Регулирует выходной уровень сэмпла.
- [SamplePitchKnob.cs](SamplePitchKnob.cs) — Меняет высоту сэмпла.
- [SampleStartKnob.cs](SampleStartKnob.cs) — Меняет начальную границу воспроизведения.
- [SwingKnob.cs](SwingKnob.cs) — Регулирует swing паттерна.
- [TrackPanKnob.cs](TrackPanKnob.cs) — Меняет панораму дорожки.
- [TrackVolumeKnob.cs](TrackVolumeKnob.cs) — Меняет громкость дорожки.

## Как работает

Регуляторы используют общую логику BaseKnob и передают значения соответствующим параметрам дорожки или паттерна.
