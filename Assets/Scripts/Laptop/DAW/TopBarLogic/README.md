# TopBarLogic

Транспорт, темп, планирование шагов и верхняя панель DAW.

Навигация [К родительской папке](../README.md) · [К общему указателю](../../../README.md)

## Скрипты

- [DAW_Bpm.cs](DAW_Bpm.cs) — Проверяет и отображает темп, публикует его изменения.
- [DAWClipLogic.cs](DAWClipLogic.cs) — Хранит состояние переключателя клиппирования.
- [DAWMetronome.cs](DAWMetronome.cs) — Планирует шаги по DSP-часам и отправляет визуальные тики.
- [DAWTabController.cs](DAWTabController.cs) — Переключает рабочие области DAW.
- [DAWTransportController.cs](DAWTransportController.cs) — Обрабатывает Play, Stop и горячую клавишу транспорта.
- [DAWTransportModeToggle.cs](DAWTransportModeToggle.cs) — Переключает режимы PAT и SONG.
- [MasterVUMeters.cs](MasterVUMeters.cs) — Отображает уровни левого и правого аудиоканалов.
- [RECbuttonController.cs](RECbuttonController.cs) — Управляет визуальным состоянием кнопки записи.
- [ScreenGlitchLoop.cs](ScreenGlitchLoop.cs) — Показывает случайные помехи экрана.

## Как работает

DAWTransportController публикует старт и остановку. DAWMetronome использует AudioSettings.dspTime для планирования шагов и отправляет события дорожкам. DAW_Bpm сообщает об изменении темпа.
