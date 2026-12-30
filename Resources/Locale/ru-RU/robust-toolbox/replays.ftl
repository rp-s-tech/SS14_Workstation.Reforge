## Воспроизведение

cmd-replay-play-desc = Возобновляет воспроизведение повтора.
cmd-replay-play-help = replay_play
cmd-replay-pause-desc = Ставит повтор на паузу.
cmd-replay-pause-help = replay_pause
cmd-replay-toggle-desc = Ставит повтор на паузу или возобновляет воспроизведение.
cmd-replay-toggle-help = replay_toggle
cmd-replay-toggle-screenshot-mode-desc = Переключает режим снимков экрана. В этом режиме панель управления повтором скрыта.
cmd-replay-toggle-screenshot-mode-help = replay_toggle_screenshot_mode
cmd-replay-stop-desc = Останавливает и выгружает повтор.
cmd-replay-stop-help = replay_stop
cmd-replay-load-desc = Загружает повтор и начинает воспроизведение.
cmd-replay-load-help = replay_load <папка повтора>
cmd-replay-load-hint = Папка с повтором
cmd-replay-skip-desc = Перематывает повтор вперёд или назад на указанный интервал.
cmd-replay-skip-help = replay_skip <число тиков или интервал времени>
cmd-replay-skip-hint = Число тиков или интервал времени (ЧЧ:ММ:СС).
cmd-replay-set-time-desc = Переходит к указанному моменту повтора.
cmd-replay-set-time-help = replay_set_time <индекс или время>
cmd-replay-set-time-hint = Индекс с нуля или время от начала повтора (ЧЧ:ММ:СС).
cmd-replay-error-time = Недопустимое значение «{ $time }». Укажите целое число или время в формате ЧЧ:ММ:СС.
cmd-replay-error-args = Неверное количество аргументов.
cmd-replay-error-no-replay = Сейчас повтор не воспроизводится.
cmd-replay-error-already-loaded = Повтор уже загружен.
cmd-replay-error-run-level = Для загрузки повтора отключитесь от сервера.
cmd-replay-toggleui-desc = Показывает или скрывает панель управления повтором.

## Запись

cmd-replay-recording-start-desc = Начинает запись повтора. Можно ограничить длительность записи.
cmd-replay-recording-start-help = Использование: replay_recording_start [имя] [перезаписать] [лимит в минутах]
cmd-replay-recording-start-success = Запись повтора началась.
cmd-replay-recording-start-already-recording = Уже ведётся запись.
cmd-replay-recording-start-error = Не удалось начать запись повтора.
cmd-replay-recording-start-hint-time = [лимит времени в минутах]
cmd-replay-recording-start-hint-name = [имя]
cmd-replay-recording-start-hint-overwrite = [перезаписать: true / false]
cmd-replay-recording-stop-desc = Останавливает запись повтора.
cmd-replay-recording-stop-help = Использование: replay_recording_stop
cmd-replay-recording-stop-success = Запись повтора остановлена.
cmd-replay-recording-stop-not-recording = Сейчас не ведётся запись.
cmd-replay-recording-stats-desc = Показывает статистику текущей записи повтора.
cmd-replay-recording-stats-help = Использование: replay_recording_stats
cmd-replay-recording-stats-result = Длительность: { $time } мин, тиков: { $ticks }, размер: { $size } МБ, скорость записи: { $rate } МБ/мин.

## Панель управления временем

replay-time-box-scrubbing-label = Динамическая перемотка
replay-time-box-replay-time-label = Время записи: { $current } / { $end } ({ $percentage } %)
replay-time-box-server-time-label = Серверное время: { $current } / { $end }
replay-time-box-index-label = Индекс: { $current } / { $total }
replay-time-box-tick-label = Тик: { $current } / { $total }
