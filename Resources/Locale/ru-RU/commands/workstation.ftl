ws-cmd-access-limit = ВНИМАНИЕ! Лимит журнала превышен на { $count } { RU-PLURAL($count, "запись", "записи", "записей") }!
ws-cmd-access-added =
    В журнал доступа сущности { $entity } добавлена запись:
     Время доступа: { $time }
     Доступ получил: { $accessor }

ws-cmd-isafk-player = <имя_игрока>

ws-cmd-clearalert-desc = Убирает оповещение у указанного игрока или у вас, если игрок не указан.
ws-cmd-clearalert-help = clearalert <тип оповещения> <имя или ID пользователя, пропустите для себя>
ws-cmd-clearalert-no-entity = У вас нет привязанной сущности.
ws-cmd-alert-no-component = У сущности игрока нет компонента оповещений.
ws-cmd-alert-invalid-type = Неизвестный тип оповещения: { $type }.
ws-cmd-showalert-desc = Показывает оповещение указанному игроку или вам, если игрок не указан.
ws-cmd-showalert-help = showalert <тип оповещения> <уровень, -1 — без уровня> <имя или ID пользователя, пропустите для себя>
ws-cmd-showalert-no-entity = Нельзя выполнить эту команду с сервера или без привязанной сущности.
ws-cmd-alert-invalid-severity = Недопустимый уровень оповещения: { $severity }.

ws-cmd-addatmos-desc = Включает симуляцию атмосферы на гриде.
ws-cmd-addatmos-help = { $command } <ID грида>
ws-cmd-atmos-parse-euid = Не удалось распознать UID сущности «{ $uid }».
ws-cmd-atmos-not-grid = Сущность с UID «{ $uid }» не существует или не является гридом.

ws-cmd-addatmos-already = На этом гриде уже есть атмосфера.
ws-cmd-addatmos-added = На грид { $uid } добавлена атмосфера.

ws-cmd-addgas-desc = Добавляет газ по указанным координатам.
ws-cmd-addgas-help = addgas <X> <Y> <UID грида> <газ> <количество молей>
ws-cmd-atmos-invalid-tile = Недопустимые координаты или тайл.

ws-cmd-deletegas-desc = Удаляет с грида все газы или только указанный газ.
ws-cmd-deletegas-help = Использование: { $command } <ID грида> <газ> / { $command } <ID грида> / { $command } <газ> / { $command }
ws-cmd-deletegas-require-grid = При выполнении команды из консоли сервера необходимо указать грид.
ws-cmd-deletegas-no-entity = У вас нет привязанной сущности, по которой можно определить грид.
ws-cmd-deletegas-no-grid = Вы не находитесь на гриде, с которого можно удалить газ.
ws-cmd-deletegas-require-id = При выполнении команды из консоли сервера необходимо указать ID грида.
ws-cmd-deletegas-no-entity-id = У вас нет привязанной сущности, по которой можно определить ID грида.
ws-cmd-deletegas-invalid-name = Недопустимое название газа: { $name }.
ws-cmd-deletegas-invalid-integer = Недопустимое значение «{ $id }». ID грида должен быть целым числом.
ws-cmd-deletegas-invalid-grid-id = Недопустимый ID грида: { $id }.
ws-cmd-deletegas-invalid-gas = Неизвестный газ: { $gas }.
ws-cmd-deletegas-missing-grid = Грид с ID { $id } не найден.
ws-cmd-deletegas-removed = Удалено { $moles } моль. Обработано тайлов: { $tiles }.
ws-cmd-deletegas-removed-gas = Удалено { $moles } моль газа { $gas }. Обработано тайлов: { $tiles }.

ws-cmd-fillgas-desc = Добавляет газ на каждый тайл грида.
ws-cmd-fillgas-help = fillgas <UID грида> <газ> <количество молей>
ws-cmd-atmos-invalid-grid-id = Недопустимый ID грида.

ws-cmd-listgases-desc = Выводит список газов и их индексы.
ws-cmd-listgases-entry = { $name } — ID: { $id }

ws-cmd-removegas-desc = Удаляет указанное количество газовой смеси.
ws-cmd-removegas-help =
    removegas <X> <Y> <ID грида> <количество> <доля>
    Если для параметра <доля> указано true, параметр <количество> задаёт долю газовой смеси, которую нужно удалить.

ws-cmd-setatmostemp-desc = Задаёт температуру на всём гриде в кельвинах.
ws-cmd-setatmostemp-help = Использование: setatmostemp <ID грида> <температура>
ws-cmd-atmos-invalid-temp = Недопустимая температура.

ws-cmd-setatmostemp-changed = Температура изменена на { $tiles } { RU-PLURAL($tiles, "тайле", "тайлах", "тайлах") }.

ws-cmd-settemp-desc = Задаёт температуру на тайле в кельвинах.
ws-cmd-settemp-help = Использование: settemp <X> <Y> <ID грида> <температура>
ws-cmd-atmos-invalid-grid = Недопустимый грид.

ws-cmd-showatmos-desc = Включает или выключает отладочную визуализацию атмосферы.
ws-cmd-showatmos-help = Использование: { $command }
ws-cmd-showatmos-enabled = Отладочная визуализация атмосферы включена.
ws-cmd-showatmos-disabled = Отладочная визуализация атмосферы выключена.

ws-cmd-fixgridatmos-desc = Восстанавливает на каждом тайле грида состав атмосферы на начало раунда.
ws-cmd-fixgridatmos-help = fixgridatmos <ID гридов>
ws-cmd-fixgridatmos-arguments = Недостаточно аргументов.
ws-cmd-fixgridatmos-no-component = У грида «{ $uid }» нет компонента атмосферы. Попробуйте команду addatmos.
ws-cmd-fixgridatmos-map = { $grid } — карта { $map }

ws-cmd-addhand-desc = Добавляет руку вашей сущности.
ws-cmd-addhand-help = Использование: { $command } <UID сущности>
ws-cmd-addhand-player-only = Только игрок может выполнить эту команду без аргументов.
ws-cmd-addhand-no-entity = У вас нет привязанной сущности, которой можно добавить руку.
ws-cmd-addhand-missing-entity = Сущность с UID { $uid } не найдена.
ws-cmd-addhand-require-entity = При выполнении команды из консоли сервера укажите сущность, которой нужно добавить руку.
ws-cmd-addhand-added = Сущности «{ $entity }» добавлена рука.

ws-cmd-appraisegrid-desc = Оценивает стоимость каждого из указанных гридов.
ws-cmd-appraisegrid-help = appraisegrid <ID гридов>
ws-cmd-appraisegrid-missing-args = Недостаточно аргументов.
ws-cmd-appraisegrid-invalid-grid = Недопустимый ID грида «{ $grid }».
ws-cmd-appraisegrid-not-found = Грид с ID «{ $grid }» не найден.
ws-cmd-appraisegrid-value = Стоимость грида { $grid } — { $value } { RU-PLURAL($value, "кредит", "кредита", "кредитов") }.
ws-cmd-appraisegrid-top-items = Самые ценные предметы:
ws-cmd-appraisegrid-item = - { $item } — { $price } { RU-PLURAL($price, "кредит", "кредита", "кредитов") }

ws-cmd-looc-desc = Отправляет сообщения в локальный внеигровой чат.
ws-cmd-looc-help = { $command } <текст>

ws-cmd-user-not-found = Пользователь с таким именем или ID не найден.
ws-cmd-user-no-entity = К пользователю не привязана сущность.

ws-cmd-fixrotations-desc = Поворачивает на юг все объекты, перекрывающие обзор, а также низкие стены и окна.
ws-cmd-tilewalls-desc = Укладывает обшивку под каждой стеной на гриде.
ws-cmd-grid-help = Использование: { $command } <ID грида> | { $command }
ws-cmd-tilereplace-desc = Заменяет на гриде плитки одного типа плитками другого типа.
ws-cmd-tilereplace-help = Использование: { $command } [<ID грида>] <исходная плитка> <новая плитка>
ws-cmd-grid-player-only = Только игрок может выполнить эту команду без указания ID грида.
ws-cmd-grid-invalid-entity = Недопустимый ID сущности «{ $id }».
ws-cmd-grid-not-found = Грид с ID { $grid } не найден.
ws-cmd-grid-missing = Вы не находитесь на гриде.
ws-cmd-grid-no-entity = С гридом { $grid } не связана сущность.
ws-cmd-fixrotations-result = Изменено сущностей: { $count }. Если заметите ошибки отображения, переподключитесь.
ws-cmd-tiles-result = Изменено плиток: { $count }.

ws-cmd-godmode-desc = Делает вашу или указанную сущность практически неуязвимой. Изменения могут оказаться необратимыми.
ws-cmd-godmode-help = Использование: { $command } / { $command } <UID сущности>
ws-cmd-godmode-no-player = При вызове команды с сервера укажите UID сущности.
ws-cmd-godmode-no-entity = К вам не привязана сущность. Укажите UID цели.
ws-cmd-godmode-invalid-id = Недопустимый ID сущности «{ $id }».
ws-cmd-godmode-not-found = Сущность с ID { $id } не найдена.
ws-cmd-godmode-enabled = Для сущности «{ $name }» с ID { $id } включён режим бога.
ws-cmd-godmode-disabled = Для сущности «{ $name }» с ID { $id } выключен режим бога.

ws-cmd-adddecal-desc = Создаёт декаль на карте.
ws-cmd-adddecal-help = { $command } <ID декали> <координата X> <координата Y> <ID грида> [angle=<угол> zIndex=<zIndex> color=<цвет>]
ws-cmd-adddecal-args =
    Требуется от 4 до 7 аргументов, получено { $count }.
    Использование: { $help }
ws-cmd-adddecal-prototype = Прототип декали «{ $id }» не найден.
ws-cmd-adddecal-x = Не удалось распознать координату X «{ $value }».
ws-cmd-adddecal-y = Не удалось распознать координату Y «{ $value }».
ws-cmd-decal-grid-id = Не удалось определить грид по ID «{ $grid }».
ws-cmd-adddecal-space = На клетке открытого космоса с координатами { $coordinates } нельзя создать декаль.
ws-cmd-adddecal-parameter = Не удалось распознать параметр «{ $value }».
ws-cmd-adddecal-angle = Не удалось распознать угол «{ $value }».
ws-cmd-adddecal-zindex = Не удалось распознать значение zIndex «{ $value }».
ws-cmd-adddecal-color = Не удалось распознать цвет «{ $value }».
ws-cmd-adddecal-unknown-key = Неизвестный параметр «{ $key }».
ws-cmd-adddecal-success = Декаль { $index } создана.
ws-cmd-adddecal-failure = Не удалось добавить декаль.

ws-cmd-editdecal-desc = Изменяет декаль.
ws-cmd-editdecal-help =
    { $command } <ID грида> <X чанка> <Y чанка> <UID декали> <режим>
    Доступные режимы:
    - position <координата X> <координата Y>
    - color <цвет>
    - id <ID прототипа>
    - rotation <угол в градусах>
    - zindex <zIndex>
    - clean <true или false>
ws-cmd-editdecal-min-args = Требуется не менее 6 аргументов.
ws-cmd-decal-invalid-index = Не удалось распознать индекс декали.
ws-cmd-editdecal-args = Требуется { $count } { RU-PLURAL($count, "аргумент", "аргумента", "аргументов") }.
ws-cmd-editdecal-parse-position = Не удалось распознать координаты.
ws-cmd-editdecal-set-position = Не удалось переместить декаль.
ws-cmd-editdecal-parse-color = Не удалось распознать цвет.
ws-cmd-editdecal-set-color = Не удалось изменить цвет декали.
ws-cmd-editdecal-set-id = Не удалось изменить ID декали.
ws-cmd-editdecal-parse-rotation = Не удалось распознать угол в градусах.
ws-cmd-editdecal-set-rotation = Не удалось повернуть декаль.
ws-cmd-editdecal-parse-zindex = Не удалось распознать значение zIndex.
ws-cmd-editdecal-set-zindex = Не удалось изменить zIndex декали.
ws-cmd-editdecal-parse-cleanable = Для режима clean укажите true или false.
ws-cmd-editdecal-set-cleanable = Не удалось изменить параметр, определяющий, можно ли смыть декаль.
ws-cmd-editdecal-mode = Недопустимый режим.

ws-cmd-rmdecal-desc = Удаляет декаль.
ws-cmd-rmdecal-help = { $command } <X чанка> <Y чанка> <UID декали> <ID грида>
ws-cmd-rmdecal-args =
    Требуется четыре аргумента.
    Использование: { $help }
ws-cmd-rmdecal-grid = Не удалось определить грид по указанному ID.
ws-cmd-rmdecal-success = Декаль { $index } удалена.
ws-cmd-rmdecal-failure = Не удалось удалить декаль { $index }.

ws-cmd-addtoband-first-uid = Не удалось распознать UID первого инструмента.
ws-cmd-addtoband-second-uid = Не удалось распознать UID второго инструмента.
ws-cmd-addtoband-inactive = Ведомый инструмент неактивен!
ws-cmd-toggleautosave-desc = Включает или отключает автосохранение карты.
ws-cmd-toggleautosave-help = toggleautosave <map> [path] — укажите путь, чтобы включить автосохранение.
ws-cmd-planet-map-id = ID карты
ws-cmd-planet-biome = Биом
ws-cmd-resave-unsupported = Команда { $command } пока не поддерживает файлы с несколькими картами или гридами, такие как { $file }.
ws-cmd-resave-failed = Не удалось пересохранить { $file }.
ws-cmd-resave-done = Все карты пересохранены.
ws-cmd-mindinfo-header =
    Игрок: { $player }, моб: { $mob }
    Роли:
ws-cmd-addnpc-desc = Добавляет сущности компонент NPC с указанной корневой задачей HTN.
ws-cmd-addnpc-help =
    Использование: { $command } <entityId> <rootTask>
        entityId — UID сущности, которой нужно добавить HTNComponent. Узнать UID можно в меню VV.
        rootTask — имя набора поведений, который будет назначен при инициализации компонента.
ws-cmd-addnpc-exists = У сущности уже есть компонент NPC.
ws-cmd-addnpc-success = Компонент ИИ добавлен.
ws-cmd-npcdomain-desc = Показывает дерево подзадач указанной составной задачи HTN.
ws-cmd-npcdomain-help = Использование: { $command } <htncompoundtask>
ws-cmd-npcdomain-missing = Составная задача HTN «{ $task }» не найдена.
ws-cmd-npcdomain-hint = составная задача
ws-cmd-lsobjectives-no-mind = У выбранной сущности нет разума!
ws-cmd-lsobjectives-header = Цели игрока { $player }:
ws-cmd-lsobjectives-none = Целей нет.

ws-cmd-biome-hint-biome = Биом
ws-cmd-biome-hint-map = ID карты
ws-cmd-biome-hint-template = Шаблон биома
ws-cmd-biome-hint-dummy-layer = ID слоя-заглушки
ws-cmd-biome-hint-offset = Смещение сида
ws-cmd-biome-hint-marker = Маркер

ws-cmd-arrivals-option = Параметр
ws-cmd-law = Закон { $number }: { $text }

ws-cmd-one-station-required = Команда работает, только если есть ровно одна станция. Укажите станцию явно с помощью команды ent или её аналога.
ws-cmd-account-missing = { $station } Счёт { $account }: (счёт не найден)
ws-cmd-account = { $station } Счёт { $account }: { $money }
ws-cmd-job-missing = { $station } Должность { $job }: (места не предусмотрены)
ws-cmd-job = { $station } Должность { $job }: { $slots }
ws-cmd-job-unlimited = без ограничений

ws-cmd-addcurrency-desc = Добавляет валюту в указанный магазин
ws-cmd-addcurrency-help = addcurrency <UID магазина> <прототип валюты> <количество>
ws-cmd-addcurrency-count = Требуется ровно 3 аргумента.
ws-cmd-addcurrency-unknown = Неизвестная валюта «{ $currency }»
ws-cmd-addcurrency-hint-uid = <UID магазина>
ws-cmd-addcurrency-hint-currency = <прототип валюты>

ws-cmd-showvalues-help = Использование: { $command } <cargosell / lathesell / melee / itemsize / drawrate>
