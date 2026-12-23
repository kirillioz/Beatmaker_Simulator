# Audio

Загрузка, владение и воспроизведение аудиоклипов дорожки.

Навигация [К родительской папке](../README.md) · [К общему указателю](../../../../../README.md)

## Скрипты

- [AudioClipReferenceRegistry.cs](AudioClipReferenceRegistry.cs) — Считает ссылки на общие клипы и освобождает принадлежащие системе клипы.
- [TrackAudioPlayer.cs](TrackAudioPlayer.cs) — Управляет клипом дорожки, реверсом и параметрами звука.
- [TrackSampleLoader.cs](TrackSampleLoader.cs) — Загружает сэмпл дорожки и отменяет предыдущую загрузку.
- [TrackVoicePlayer.cs](TrackVoicePlayer.cs) — Управляет пулом AudioSource и запланированным воспроизведением.

## Как работает

TrackAudioPlayer владеет ссылкой на клип и применяет настройки. TrackVoicePlayer воспроизводит голоса через AudioSource. Реестр учитывает совместное использование клипов при клонировании дорожек.
