# Beatmaker Simulator

Unity-проект с виртуальным ноутбуком и DAW Rotten Loops. В студии можно взять семпл из библиотеки, собрать паттерн в секвенсоре и отредактировать ноты и огибающие дорожки.

## Запуск

1. Открой проект в Unity **6000.2.14f1**.
2. Открой [SampleScene](Assets/Scripts/Scenes/SampleScene.unity) и включи Play Mode.
3. В Rotten Loops перетащи звук из Browser в секвенсор. Нажми на имя дорожки, чтобы открыть Channel Settings. Кнопки **NOTE MATRIX** и **ENV** открывают редакторы дорожки.

## По коду и интерфейсу

- [Карта скриптов](Assets/Scripts/README.md)
- [Устройство DAW](Assets/Scripts/Laptop/DAW/README.md)
- [Управление Note Matrix](Assets/Scripts/Laptop/DAW/NoteMatrix/README.md)
- [Огибающие и режимы FULL/GATE](Assets/Scripts/Laptop/DAW/Sequencer/Channel/SampleEnvelope_README.md)
- [Как добавить подсказку](Assets/Scripts/Laptop/DAW/HintBar/README.md)
- [Макеты и экспорт графики](Design/README.md)

Номер канала микшера сохраняется в настройках дорожки и синхронизируется между окнами. Маршрутизация аудио через микшер пока в разработке.
