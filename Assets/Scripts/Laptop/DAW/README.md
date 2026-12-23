# DAW

Музыкальная рабочая область DAW, загрузка аудио и расчёт интервалов swing.

Навигация [К родительской папке](../README.md) · [К общему указателю](../../README.md)

## Подсистемы

- [Browser](Browser/README.md) — Просмотр библиотеки сэмплов, предпрослушивание и перетаскивание.
- [DSP](DSP/README.md) — Отображение параметров обработки аудио.
- [Effects](Effects/README.md) — Декоративные эффекты элементов интерфейса DAW.
- [HintBar](HintBar/README.md) — Подсказки интерфейса и строка состояния.
- [NoteMatrix](NoteMatrix/README.md) — Редактирование нот дорожки и параметры музыкальной сетки.
- [Sequencer](Sequencer/README.md) — Интерфейс пошагового секвенсора и его прокрутки.
- [TopBarLogic](TopBarLogic/README.md) — Транспорт, темп, планирование шагов и верхняя панель DAW.

## Скрипты

- [AudioFileLoader.cs](AudioFileLoader.cs) — Формирует файловый URI и загружает AudioClip.
- [SwingTimingCalculator.cs](SwingTimingCalculator.cs) — Вычисляет длительность шага с учётом swing.

## Связи систем

- Browser загружает клип для предпрослушивания или передачи дорожке.
- Sequencer/Track управляет клипом; AudioDSP/Pitch определяет корневую ноту.
- TopBarLogic планирует шаги по DSP-времени, Track воспроизводит их.
- NoteMatrix использует данные из Sequencer/Pattern.

[Прежние архитектурные заметки](%D0%90%D1%80%D1%85%D0%B8%D1%82%D0%B5%D0%BA%D1%82%D1%83%D1%80%D0%B0.md) могут содержать устаревшие детали.
