## Общие ошибки и подсказки

cmd-hint-float = [дробное число]
cmd-invalid-arg-number-error = Недопустимое количество аргументов.
cmd-parse-failure-integer = «{ $arg }» — недопустимое целое число.
cmd-parse-failure-float = «{ $arg }» — недопустимое число с плавающей точкой.
cmd-parse-failure-bool = «{ $arg }» — недопустимое логическое значение.
cmd-parse-failure-uid = «{ $arg }» — недопустимый UID сущности.
cmd-parse-failure-mapid = «{ $arg }» — недопустимый ID карты.
cmd-parse-failure-enum = В перечислении { $enum } нет значения «{ $arg }».
cmd-parse-failure-grid = Не удалось определить грид по значению «{ $arg }».
cmd-parse-failure-cultureinfo = «{ $arg }» — недопустимый код локали.
cmd-parse-failure-entity-exist = Сущность с UID { $arg } не найдена.
cmd-parse-failure-session = Сессия пользователя { $username } не найдена.
cmd-parse-failure-session-guid = Сессия с GUID { $guid } не найдена.
cmd-error-file-not-found = Файл «{ $file }» не найден.
cmd-error-dir-not-found = Каталог «{ $dir }» не найден.
cmd-failure-no-attached-entity = К этой консоли не привязана сущность.

## Справка

cmd-help-desc = Показывает общую справку или справку по конкретной команде.

cmd-help-help = Использование: { $command } [имя команды]
    Укажите имя команды, чтобы прочитать справку по ней. Без аргументов откроется общая справка.

cmd-help-no-args = Чтобы получить справку, введите «help <команда>». Для списка команд введите «list», для поиска по имени — «list <фильтр>».
cmd-help-unknown = Неизвестная команда: { $command }
cmd-help-top = { $command } — { $description }
cmd-help-invalid-args = Недопустимое количество аргументов.
cmd-help-arg-cmdname = [имя команды]

## Переменные конфигурации

cmd-cvar-desc = Показывает или изменяет значение переменной конфигурации (CVar).

cmd-cvar-help = Использование: { $command } <имя | ?> [значение]
    Укажите значение, чтобы изменить переменную. Без значения команда покажет текущее значение переменной.
    Введите «cvar ?», чтобы увидеть список зарегистрированных переменных.

cmd-cvar-invalid-args = Укажите один или два аргумента.
cmd-cvar-not-registered = Переменная «{ $cvar }» не зарегистрирована. Введите «cvar ?», чтобы увидеть список доступных переменных.
cmd-cvar-parse-error = Неверный формат значения для типа { $type }.
cmd-cvar-compl-list = Список доступных переменных конфигурации
cmd-cvar-arg-name = <имя | ?>
cmd-cvar-value-hidden = <значение скрыто>
cmd-cvar_subs-desc = Показывает подписки на событие OnValueChanged для указанной переменной конфигурации.
cmd-cvar_subs-help = Использование: { $command } <имя>
cmd-cvar_subs-invalid-args = Укажите ровно один аргумент.
cmd-cvar_subs-arg-name = <имя>

## Список команд и выполнение на сервере

cmd-list-desc = Выводит список доступных команд. Можно задать фильтр по имени.

cmd-list-help = Использование: { $command } [фильтр]
    Показывает доступные команды. Чтобы найти команды по части имени, укажите её в качестве фильтра.

cmd-list-heading = S — сервер, C — клиент{"\u000A"}  КОМАНДА                         ОПИСАНИЕ{"\u000A"}------------------------------------------{"\u000A"}
cmd-list-arg-filter = [фильтр]
cmd-remoteexec-desc = Выполняет команду на сервере.

cmd-remoteexec-help = Использование: > <команда> [аргумент] [аргумент...]
    Выполняет команду на сервере. Если у клиента есть одноимённая команда, без префикса «>» выполнится клиентская.

## Сборка мусора и память

cmd-gc-desc = Запускает сборку мусора (GC).

cmd-gc-help = Использование: { $command } [поколение]
    Вызывает GC.Collect(). Если указать номер поколения, вызывает GC.Collect(int).
    Для полной сборки мусора с уплотнением кучи больших объектов используйте «gcf».

cmd-gc-failed-parse = Не удалось разобрать аргумент.
cmd-gc-arg-generation = [поколение]
cmd-gcf-desc = Запускает полную сборку мусора с уплотнением кучи больших объектов.

cmd-gcf-help = Использование: { $command }
    Вызывает GC.Collect(2, GCCollectionMode.Forced, true, true) и уплотняет кучу больших объектов (LOH).
    Возможна пауза в несколько сотен миллисекунд.

cmd-gc_mode-desc = Показывает или изменяет режим задержки сборщика мусора.

cmd-gc_mode-help = Использование: { $command } [режим]
    Без аргументов показывает текущий режим. Чтобы изменить его, укажите значение GCLatencyMode.

cmd-gc_mode-current = Текущий режим задержки GC: { $prevMode }
cmd-gc_mode-possible = Доступные режимы:
cmd-gc_mode-option = - { $mode }
cmd-gc_mode-unknown = Неизвестный режим задержки GC: { $arg }
cmd-gc_mode-attempt = Смена режима задержки GC: { $prevMode } → { $mode }
cmd-gc_mode-result = Установленный режим задержки GC: { $mode }
cmd-gc_mode-arg-type = [режим]
cmd-mem-desc = Показывает сведения об управляемой памяти.
cmd-mem-help = Использование: { $command }

cmd-mem-report = Размер кучи: { TOSTRING($heapSize, "N0") }
    Всего выделено: { TOSTRING($totalAllocated, "N0") }

## Диагностика, сборки и сценарии

cmd-physics-overlay = Неизвестный оверлей «{ $overlay }»
cmd-lsasm-desc = Группирует загруженные сборки по контексту загрузки.
cmd-lsasm-help = Использование: lsasm
cmd-exec-desc = Выполняет сценарий из каталога пользовательских данных игры.

cmd-exec-help = Использование: { $command } <имя файла>
    Каждая строка файла выполняется как отдельная команда. Строки, начинающиеся с #, пропускаются.

cmd-exec-arg-filename = <имя файла>
cmd-dump_net_comps-desc = Выводит таблицу сетевых компонентов.
cmd-dump_net_comps-help = Использование: { $command }
cmd-dump_net_comps-error-writeable = Регистрация ещё открыта. Сетевые идентификаторы пока не созданы.
cmd-dump_net_comps-header = Зарегистрированные сетевые компоненты:
cmd-dump_event_tables-desc = Выводит таблицы направленных событий для сущности.
cmd-dump_event_tables-help = Использование: { $command } <UID сущности>
cmd-dump_event_tables-missing-arg-entity = Укажите UID сущности.
cmd-dump_event_tables-error-entity = Недопустимая сущность.
cmd-dump_event_tables-arg-entity = <UID сущности>

## Мониторы отладки

cmd-monitor-desc = Показывает или скрывает выбранный монитор отладки в меню F3.

cmd-monitor-help = Использование: { $command } <имя>
    Доступные мониторы: { $monitors }
    Чтобы скрыть все мониторы, укажите «-all». Чтобы показать все, укажите «+all».

cmd-monitor-arg-monitor = <монитор>
cmd-monitor-invalid-name = Неизвестный монитор отладки.
cmd-monitor-arg-count = Укажите имя монитора.
cmd-monitor-minus-all-hint = Скрывает все мониторы
cmd-monitor-plus-all-hint = Показывает все мониторы

## Карты и освещение

cmd-set-ambient-light-desc = Устанавливает цвет фонового освещения карты в формате sRGB.
cmd-set-ambient-light-help = Использование: { $command } <ID карты> <r> <g> <b> <a>
cmd-set-ambient-light-parse = Каждый канал цвета должен быть целым числом от 0 до 255.
cmd-savemap-desc = Сохраняет карту на диск. Для уже инициализированной карты требуется принудительное сохранение.
cmd-savemap-help = Использование: { $command } <ID карты> <путь> [принудительно: true / false]
cmd-savemap-not-exist = Целевая карта не существует.
cmd-savemap-init-warning = Для сохранения инициализированной карты укажите true в последнем аргументе.
cmd-savemap-attempt = Сохранение карты { $mapId } в «{ $path }»…
cmd-savemap-success = Карта успешно сохранена.
cmd-savemap-error = Не удалось сохранить карту. Подробности в журнале сервера.
cmd-hint-savemap-id = <ID карты>
cmd-hint-savemap-path = <путь>
cmd-hint-savemap-force = [принудительно: true / false]
cmd-loadmap-desc = Загружает карту с диска в игру.
cmd-loadmap-help = Использование: { $command } <ID карты> <путь> [x] [y] [угол поворота] [сохранять UID из YAML]
cmd-loadmap-nullspace = Нельзя загрузить карту с ID 0.
cmd-loadmap-exists = Карта { $mapId } уже существует.
cmd-loadmap-success = Карта { $mapId } загружена из «{ $path }».
cmd-loadmap-error = Не удалось загрузить карту из «{ $path }».
cmd-hint-loadmap-x-position = [координата X]
cmd-hint-loadmap-y-position = [координата Y]
cmd-hint-loadmap-rotation = [угол поворота]
cmd-hint-loadmap-uids = [сохранять UID из YAML: true / false]
cmd-hint-savebp-id = <ID сущности грида>

## Браузер и ресурсы клиента

cmd-flushcookies-desc = Записывает файлы cookie встроенного браузера CEF на диск.

cmd-flushcookies-help = Использование: { $command }
    Помогает сохранить файлы cookie при аварийном завершении работы. Запись выполняется асинхронно.

cmd-ldrsc-desc = Предварительно кэширует ресурс.
cmd-ldrsc-help = Использование: { $command } <путь> <тип>
cmd-rldrsc-desc = Перезагружает указанный ресурс.
cmd-rldrsc-help = Использование: { $command } <путь> <тип>
cmd-gridtc-desc = Подсчитывает плитки на гриде.
cmd-gridtc-help = Использование: { $command } <ID грида>
cmd-guidump-desc = Сохраняет дерево интерфейса в файл /guidump.txt в каталоге пользовательских данных.
cmd-guidump-help = Использование: { $command }

## Интерфейс и буфер обмена

cmd-uitest-desc = Открывает тестовое окно интерфейса.
cmd-uitest-help = Использование: { $command } [вкладка]
cmd-uitest2-desc = Открывает системное окно для тестирования элементов интерфейса.
cmd-uitest2-help = Использование: { $command } [вкладка]
cmd-uitest2-arg-tab = <вкладка>
cmd-uitest2-error-args = Укажите не более одного аргумента.
cmd-uitest2-error-tab = Неизвестная вкладка «{ $value }».
cmd-uitest2-title = Тест интерфейса 2
cmd-setclipboard-desc = Записывает текст в системный буфер обмена.
cmd-setclipboard-help = Использование: { $command } <текст>
cmd-getclipboard-desc = Читает текст из системного буфера обмена.
cmd-getclipboard-help = Использование: { $command }

## Отрисовка и чанки

cmd-togglelight-desc = Включает или отключает отрисовку света.
cmd-togglelight-help = Использование: { $command }
cmd-togglefov-desc = Переключает поле зрения клиента.
cmd-togglefov-help = Использование: { $command }
cmd-togglehardfov-desc = Переключает жёсткое ограничение поля зрения на клиенте для отладки space-station-14#2353.
cmd-togglehardfov-help = Использование: { $command }
cmd-toggleshadows-desc = Включает или отключает отрисовку теней.
cmd-toggleshadows-help = Использование: { $command }
cmd-togglelightbuf-desc = Переключает отрисовку освещения и теней. На поле зрения не влияет.
cmd-togglelightbuf-help = Использование: { $command }
cmd-chunkinfo-desc = Получает информацию о чанке под курсором мыши.
cmd-chunkinfo-help = Использование: { $command }
cmd-chunkentities-desc = Выводит список сущностей чанков в области обзора клиента или в заданном радиусе.
cmd-chunkentities-help = Использование: { $command } [<корневая сущность> <x> <y> <радиус>]
cmd-chunkentities-error-invalid-root = Недопустимая корневая сущность: { $root }
cmd-chunkentities-error-parse = Координаты x, y и радиус должны быть числами.
cmd-chunkentities-error-nullspace = Камера находится в нуль-пространстве.
cmd-chunkentities-error-no-map = Не найдена сущность карты { $map }, на которой находится камера.
cmd-chunkentities-range-header = Сущности чанков для { $root } в радиусе { $range } от точки ({ $x }, { $y }):
cmd-chunkentities-viewport-header = Сущности чанков в области обзора клиента на карте { $map } ({ $viewport }):
cmd-chunkentities-total = Всего: { $count }
cmd-chunkentities-root-count = Корневая сущность { $root }: { $count }
cmd-chunkentities-entry = { $netEntity } UID={ $uid } корень={ $root } чанк={ $chunk } компонентов={ $componentCount } { $name }
cmd-chunkentities-arg-root = <корневая сущность>
cmd-chunkentities-arg-x = <x>
cmd-chunkentities-arg-y = <y>
cmd-chunkentities-arg-range = <радиус>
cmd-rldshader-desc = Перезагружает все шейдеры.
cmd-rldshader-help = Использование: { $command }
cmd-cldbglyr-desc = Переключает отладочные слои поля зрения и освещения.

cmd-cldbglyr-help = Использование: { $command } [fov | light]
    Выберите слой поля зрения (fov) или освещения (light). Без аргументов команда отключает оба слоя.

## Клавиши и привязки

cmd-key-info-desc = Показывает сведения о клавише.
cmd-key-info-help = Использование: { $command } <клавиша>
cmd-bind-desc = Привязывает команду ввода к клавише.

cmd-bind-help = Использование: { $command } { cmd-bind-arg-key } { cmd-bind-arg-mode } { cmd-bind-arg-command }
    Привязки не сохраняются автоматически. Введите «svbind», чтобы сохранить их.

cmd-bind-arg-key = <имя клавиши>
cmd-bind-arg-mode = <режим привязки>
cmd-bind-arg-command = <команда ввода>

## Сеть и консоль

cmd-net-draw-interp-desc = Переключает отладочную отрисовку сетевой интерполяции.
cmd-net-draw-interp-help = Использование: { $command }
cmd-net-watch-ent-desc = Выводит в консоль все сетевые обновления указанной сущности.
cmd-net-watch-ent-help = Использование: { $command } <0|UID сущности>
cmd-net-refresh-desc = Запрашивает полное состояние сервера.
cmd-net-refresh-help = Использование: { $command }
cmd-net-entity-report-desc = Переключает панель отчёта о сетевых сущностях.
cmd-net-entity-report-help = Использование: { $command }
cmd-fill-desc = Заполняет консоль тестовыми сообщениями.

cmd-fill-help = Использование: { $command }
    Заполняет консоль произвольными сообщениями для отладки.

cmd-cls-desc = Очищает консоль.

cmd-cls-help = Использование: { $command }
    Удаляет все сообщения из консоли отладки.

cmd-sendgarbage-desc = Отправляет мусор на сервер.

cmd-sendgarbage-help = Использование: { $command }
    «Нет, ты» (no u). В ответ сервер разорвёт соединение.

## Гриды и карты

cmd-loadgrid-desc = Загружает грид из файла на существующую карту.
cmd-loadgrid-help = Использование: { $command } <ID карты> <путь> [x y] [угол поворота] [сохранять UID из YAML]
cmd-loc-desc = Выводит в консоль абсолютные координаты сущности игрока.
cmd-loc-help = Использование: { $command }
cmd-tpgrid-desc = Телепортирует грид в новое место.
cmd-tpgrid-help = Использование: { $command } <ID грида> <X> <Y> [<ID карты>]
cmd-rmgrid-desc = Удаляет указанный грид с карты.
cmd-rmgrid-help = Использование: { $command } <ID грида>
cmd-mapinit-desc = Инициализирует указанную карту.
cmd-mapinit-help = Использование: { $command } <ID карты>
cmd-lsmap-desc = Перечисляет карты.
cmd-lsmap-help = Использование: { $command }
cmd-lsgrid-desc = Перечисляет гриды.
cmd-lsgrid-help = Использование: { $command }
cmd-addmap-desc = Создаёт пустую карту в текущем раунде, если указанный ID свободен.
cmd-addmap-help = Использование: { $command } <ID карты> [отложить инициализацию]
cmd-rmmap-desc = Удаляет карту из мира. Нуль-пространство удалить нельзя.
cmd-rmmap-help = Использование: { $command } <ID карты>
cmd-pausemap-desc = Приостанавливает симуляцию на указанной карте.
cmd-pausemap-help = Использование: pausemap <ID карты>
cmd-unpausemap-desc = Возобновляет симуляцию на указанной карте.
cmd-unpausemap-help = Использование: unpausemap <ID карты>
cmd-querymappaused-desc = Проверяет, приостановлена ли симуляция на карте.
cmd-querymappaused-help = Использование: querymappaused <ID карты>
cmd-savegrid-desc = Сохраняет грид на диск.
cmd-savegrid-help = Использование: { $command } <ID грида> <путь>
cmd-testbed-desc = Загружает стенд для проверки физики на указанной карте.
cmd-testbed-help = Использование: { $command } <ID карты> <тест>

## Компоненты и наблюдение

cmd-addcomp-desc = Добавляет компонент сущности.
cmd-addcomp-help = Использование: { $command } <UID сущности> <имя компонента>
cmd-addcompc-desc = Добавляет компонент сущности на клиенте.
cmd-addcompc-help = Использование: { $command } <UID сущности> <имя компонента>
cmd-rmcomp-desc = Удаляет компонент у сущности.
cmd-rmcomp-help = Использование: { $command } <UID сущности> <имя компонента>
cmd-rmcompc-desc = Удаляет компонент у сущности на клиенте.
cmd-rmcompc-help = Использование: { $command } <UID сущности> <имя компонента>
cmd-addview-desc = Позволяет подписаться на просмотр сущности в целях отладки.
cmd-addview-help = Использование: { $command } <UID сущности>
cmd-addviewc-desc = Позволяет подписаться на просмотр сущности на клиенте в целях отладки.
cmd-addviewc-help = Использование: { $command } <UID сущности>
cmd-removeview-desc = Позволяет отписаться от просмотра сущности в целях отладки.
cmd-removeview-help = Использование: { $command } <UID сущности>

## Журналирование

cmd-loglevel-desc = Изменяет уровень журналирования для указанной категории.

cmd-loglevel-help = Использование: { $command } <категория> <уровень>
    Категория (sawmill) — метка в начале сообщения журнала.
    Уровень должен соответствовать одному из значений LogLevel.
    Укажите null, чтобы сбросить уровень для этой категории.

cmd-testlog-desc = Записывает тестовое сообщение в журнал указанной категории.

cmd-testlog-help = Использование: { $command } <категория> <уровень> <сообщение>
    Категория (sawmill) — метка в начале сообщения журнала.
    Уровень должен соответствовать одному из значений LogLevel.
    Заключите сообщение с пробелами в двойные кавычки.

## Инструменты отладки

cmd-vv-desc = Открывает просмотр переменных.
cmd-vv-help = Использование: { $command } <ID сущности|имя интерфейса IoC|имя интерфейса SIoC>
cmd-showvelocities-desc = Отображает угловую и линейную скорости.
cmd-showvelocities-help = Использование: { $command }
cmd-setinputcontext-desc = Устанавливает активный контекст ввода.
cmd-setinputcontext-help = Использование: { $command } <контекст>
cmd-forall-desc = Запускает команду для всех сущностей с данным компонентом.
cmd-forall-help = Использование: { $command } <запрос BQL> do <команда...>
cmd-delete-desc = Удаляет сущность с указанным ID.
cmd-delete-help = Использование: { $command } <UID сущности>
cmd-showtime-desc = Показывает время сервера.
cmd-showtime-help = Использование: { $command }

## Управление сервером

cmd-restart-desc = Корректно перезапускает весь сервер вместе с раундом.
cmd-restart-help = Использование: { $command }
cmd-shutdown-desc = Корректно выключает сервер.
cmd-shutdown-help = Использование: { $command } [<причина>]
cmd-shutdown-hint-1 = Причина
cmd-saveconfig-desc = Сохраняет текущую конфигурацию в файл.
cmd-saveconfig-help = Использование: { $command }
cmd-netaudit-desc = Выводит информацию о безопасности NetMsg.
cmd-netaudit-help = Использование: { $command }

## Игроки и перемещение

cmd-tp-desc = Телепортирует игрока по указанным координатам.
cmd-tp-help = Использование: { $command } <x> <y> [<ID карты>]
cmd-tpto-desc = Телепортирует вас к указанному игроку или сущности. Если задать дополнительные цели, вместо вас переместятся они.
cmd-tpto-help = Использование: { $command } <имя пользователя|NetEntity> [имя пользователя|NetEntity]...
cmd-tpto-destination-hint = цель (NetEntity или имя пользователя)
cmd-tpto-victim-hint = перемещаемая сущность (NetEntity или имя пользователя)
cmd-tpto-parse-error = Не удаётся распознать сущность или игрока: { $str }
cmd-listplayers-desc = Показывает список подключённых игроков.
cmd-listplayers-help = Использование: { $command }
cmd-kick-desc = Отключает указанного игрока от сервера.
cmd-kick-help = Использование: { $command } <имя игрока> [<причина>]
cmd-spin-desc = Заставляет сущность вращаться. По умолчанию выбирает родительскую сущность игрока.
cmd-spin-help = Использование: { $command } <угловая скорость> [сопротивление] [UID сущности]
cmd-rldloc-desc = Перезагружает файлы локализации на клиенте и сервере.
cmd-rldloc-help = Использование: { $command }

## Сущности

cmd-spawn-desc = Создаёт сущность определённого типа.
cmd-spawn-help = Использование: { $command } <прототип> | { $command } <прототип> <ID опорной сущности> | { $command } <прототип> <x> <y>
cmd-cspawn-desc = Спавнит на стороне клиента сущность определённого типа у ваших ног.
cmd-cspawn-help = Использование: { $command } <тип сущности>
cmd-dumpentities-desc = Выводит список сущностей.

cmd-dumpentities-help = Использование: { $command }
    Выводит UID и прототип каждой сущности.

cmd-getcomponentregistration-desc = Получает информацию о регистрации компонента.
cmd-getcomponentregistration-help = Использование: { $command } <имя компонента>
cmd-showrays-desc = Переключает отрисовку физических лучей для отладки. Время показа в секундах может быть дробным.
cmd-showrays-help = Использование: { $command } <время показа в секундах>
cmd-disconnect-desc = Немедленно отключает вас от сервера и возвращает в главное меню.
cmd-disconnect-help = Использование: { $command }
cmd-entfo-desc = Отображает подробную диагностику сущности.

cmd-entfo-help = Использование: { $command } <UID сущности>
    Для клиентской сущности поставьте перед UID латинскую букву «c».

cmd-fuck-desc = Вызывает исключение.
cmd-fuck-help = Использование: { $command }
cmd-showpos-desc = Показывает или скрывает позиции сущностей на экране.
cmd-showpos-help = Использование: { $command }
cmd-showrot-desc = Показывает или скрывает углы поворота сущностей на экране.
cmd-showrot-help = Использование: { $command }
cmd-showvel-desc = Показывает или скрывает локальные скорости сущностей на экране.
cmd-showvel-help = Использование: { $command }
cmd-showangvel-desc = Показывает или скрывает угловые скорости сущностей на экране.
cmd-showangvel-help = Использование: { $command }
cmd-sggcell-desc = Перечисляет сущности, закреплённые в указанной ячейке грида.

cmd-sggcell-help = Использование: { $command } <ID грида> <x,y>
    Введите две целые координаты через запятую без пробелов. Например, 3,-2.

cmd-overrideplayername-desc = Меняет имя игрока для следующего подключения к серверу.
cmd-overrideplayername-help = Использование: { $command } <имя>
cmd-showanchored-desc = Показывает сущности, закреплённые на указанной плитке.
cmd-showanchored-help = Использование: { $command }
cmd-dmetamem-desc = Выводит члены типа в формате, подходящем для файла конфигурации песочницы.
cmd-dmetamem-help = Использование: { $command } <тип>
cmd-launchauth-desc = Загружает токены аутентификации из данных лаунчера для тестирования работающих серверов.
cmd-launchauth-help = Использование: { $command } <имя аккаунта>
cmd-lightbb-desc = Переключает отображение границ источников света.
cmd-lightbb-help = Использование: { $command }

## Мониторы и клиент

cmd-monitorinfo-desc = Показывает сведения о мониторе и доступных видеорежимах.
cmd-monitorinfo-help = Использование: { $command } <ID монитора>
cmd-setmonitor-desc = Переносит окно игры на выбранный монитор.
cmd-setmonitor-help = Использование: { $command } <ID монитора>
cmd-physics-desc = Показывает отладочный оверлей физики, указанный в аргументе.
cmd-physics-help = Использование: { $command } <aabbs / com / contactnormals / contactpoints / distance / joints / shapeinfo / shapes>
cmd-hardquit-desc = Немедленно завершает работу игрового клиента.

cmd-hardquit-help = Использование: { $command }
    Мгновенно закрывает клиент, даже не сказав серверу «пока».

cmd-quit-desc = Корректно завершает работу игрового клиента.

cmd-quit-help = Использование: { $command }
    Уведомляет подключённый сервер и завершает работу клиента.

## Инструменты разработчика

cmd-csi-desc = Открывает интерактивную консоль C#.
cmd-csi-help = Использование: { $command }
cmd-scsi-desc = Открывает интерактивную консоль C# на сервере.
cmd-scsi-help = Использование: { $command }
cmd-watch-desc = Открывает окно просмотра переменных.
cmd-watch-help = Использование: { $command }
cmd-showspritebb-desc = Показывает или скрывает границы спрайтов.
cmd-showspritebb-help = Использование: { $command }
cmd-togglelookup-desc = Переключает отображение границ поиска сущностей на оверлее.
cmd-togglelookup-help = Использование: { $command }
cmd-net_entityreport-desc = Переключает панель отчёта о сетевых сущностях.
cmd-net_entityreport-help = Использование: { $command }
cmd-net_refresh-desc = Запрашивает полное состояние сервера.
cmd-net_refresh-help = Использование: { $command }
cmd-net_graph-desc = Переключает панель статистики сети.
cmd-net_graph-help = Использование: { $command }
cmd-net_watchent-desc = Выводит в консоль все сетевые обновления указанной сущности.
cmd-net_watchent-help = Использование: { $command } <0|UID сущности>
cmd-net_draw_interp-desc = Переключает отладочную отрисовку сетевой интерполяции.
cmd-net_draw_interp-help = Использование: { $command }
cmd-vram-desc = Отображает статистику использования видеопамяти игрой.
cmd-vram-help = Использование: { $command }
cmd-showislands-desc = Показывает физические тела в каждом острове симуляции.
cmd-showislands-help = Использование: { $command }
cmd-showgridnodes-desc = Показывает узлы, используемые для разделения грида.
cmd-showgridnodes-help = Использование: { $command }
cmd-profsnap-desc = Создаёт снимок данных профилировщика.
cmd-profsnap-help = Использование: { $command }
cmd-devwindow-desc = Открывает окно разработчика.
cmd-devwindow-help = Использование: { $command }
cmd-scene-desc = Немедленно переключает сцену или состояние интерфейса.
cmd-scene-help = Использование: { $command } <имя класса>
cmd-szr_stats-desc = Показывает статистику сериализатора.
cmd-szr_stats-help = Использование: { $command }
cmd-hwid-desc = Возвращает текущий идентификатор оборудования (HWID).
cmd-hwid-help = Использование: { $command }

## Просмотр переменных

cmd-vvread-desc = Читает значение по указанному пути через просмотр переменных (VV).
cmd-vvread-help = Использование: { $command } <путь>
cmd-vvwrite-desc = Изменяет значение по указанному пути через просмотр переменных (VV).
cmd-vvwrite-help = Использование: { $command } <путь> <значение>
cmd-vvinvoke-desc = Вызывает метод по указанному пути через просмотр переменных (VV).
cmd-vvinvoke-help = Использование: { $command } <путь> [аргументы...]

## Служебные команды

cmd-dump_dependency_injectors-desc = Выводит содержимое кэша внедрения зависимостей IoCManager.
cmd-dump_dependency_injectors-help = Использование: { $command }
cmd-dump_dependency_injectors-total-count = Общее количество: { $total }
cmd-dump_netserializer_type_map-desc = Выводит таблицу типов NetSerializer и хеш сериализатора.
cmd-dump_netserializer_type_map-help = Использование: { $command }
cmd-hub_advertise_now-desc = Немедленно отправляет сведения о сервере в главный хаб.
cmd-hub_advertise_now-help = Использование: { $command }
cmd-echo-desc = Выводит переданные аргументы в консоль.
cmd-echo-help = Использование: { $command } "<сообщение>"
cmd-vfs_ls-desc = Показывает содержимое каталога в виртуальной файловой системе (VFS).

cmd-vfs_ls-help = Использование: { $command } <путь>
    Пример: vfs_ls /Assemblies

cmd-vfs_ls-err-args = Укажите ровно один аргумент.
cmd-vfs_ls-hint-path = <путь>
cmd-reloadtiletextures-desc = Перезагружает атлас текстур плиток, чтобы обновить их спрайты без перезапуска.
cmd-reloadtiletextures-help = Использование: { $command }
cmd-audio_length-desc = Показывает длительность аудиофайла.
cmd-audio_length-help = Использование: { $command } { cmd-audio_length-arg-file-name }
cmd-audio_length-arg-file-name = <имя файла>
cmd-pvs-override-info-desc = Показывает переопределения PVS для сущности.
cmd-pvs-override-info-empty = У сущности { $nuid } нет переопределений PVS.
cmd-pvs-override-info-global = Для сущности { $nuid } задано глобальное переопределение PVS.
cmd-pvs-override-info-clients = Для сущности { $nuid } задано переопределение PVS в сессиях { $clients }.

## Локализация

cmd-localization_set_culture-desc = Устанавливает локаль по умолчанию для менеджера локализации клиента.
cmd-localization_set_culture-help = Использование: { $command } <код локали>
cmd-localization_set_culture-culture-name = <код локали>
cmd-localization_set_culture-changed = Установлена локаль { $code } ({ $nativeName } / { $englishName }).
cmd-addmap-hint-2 = Отложить инициализацию карты [true / false]
