# Pitch

Определение основной частоты и MIDI-ноты сэмпла с очередью фонового анализа.

Навигация [К родительской папке](../README.md) · [К общему указателю](../../README.md)

## Скрипты

- [AudioPitchDetector.cs](AudioPitchDetector.cs) — Запускает анализ окон аудио и возвращает результат определения ноты.
- [AudioSampleAnalyzer.cs](AudioSampleAnalyzer.cs) — Читает PCM-окна AudioClip и преобразует каналы в моно.
- [PitchAnalysisSession.cs](PitchAnalysisSession.cs) — Объединяет результаты YIN и спектрального анализа.
- [PitchCandidate.cs](PitchCandidate.cs) — Хранит кандидата частоты и оценку качества.
- [PitchCandidateAggregator.cs](PitchCandidateAggregator.cs) — Объединяет кандидатов YIN из разных окон.
- [PitchDetectionResult.cs](PitchDetectionResult.cs) — Представляет результат определения ноты.
- [PitchDetectionScheduler.cs](PitchDetectionScheduler.cs) — Последовательно выполняет запросы анализа и учитывает отмену.
- [PitchMath.cs](PitchMath.cs) — Математические функции для фонового анализа.
- [PitchResultSelector.cs](PitchResultSelector.cs) — Выбирает итоговую оценку по результатам анализаторов.
- [RootNoteDetectionState.cs](RootNoteDetectionState.cs) — Описывает состояние поиска корневой ноты.
- [SpectrumPitchAggregator.cs](SpectrumPitchAggregator.cs) — Объединяет спектральные оценки по окнам.
- [SpectrumPitchEstimator.cs](SpectrumPitchEstimator.cs) — Выполняет FFT и ищет основную частоту по гармоникам.
- [TrackPitchDetectionController.cs](TrackPitchDetectionController.cs) — Управляет запросом анализа и его отменой для дорожки.
- [YinPitchEstimator.cs](YinPitchEstimator.cs) — Оценивает период сигнала алгоритмом YIN.

## Порядок работы

TrackPitchDetectionController → PitchDetectionScheduler → AudioPitchDetector. Сессия объединяет оценки YIN и FFT, затем контроллер передаёт результат дорожке.

Проверка в Unity — загрузить сэмпл на дорожку и наблюдать состояние Root Note.

## Как работает

Контроллер дорожки ставит запрос в PitchDetectionScheduler. AudioPitchDetector читает PCM на главном потоке, выполняет анализ YIN и FFT в фоне и возвращает результат на главный поток. Для длинных клипов используются до 32 окон.
