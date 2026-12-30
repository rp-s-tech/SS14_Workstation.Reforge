ws-cmd-adminremarks-help = Использование: { $command }

ws-cmd-owoify-desc = Когда хочется, чтобы всё было по-кошачьи. Применяет кошачий акцент OwOAccent к названию и описанию сущности.
ws-cmd-owoify-help = { $command } <ID сущности>

ws-cmd-pardon-not-found = Бан с ID { $id } не найден.

ws-cmd-remove-uid-help = Использование: { $command } <uid>
ws-cmd-rmbodypart-desc = Отсоединяет указанную часть тела, если она прикреплена.
ws-cmd-rmstorage-desc = Извлекает указанную сущность из хранилища, если она в нём находится.
ws-cmd-rmmechanism-desc = Извлекает указанный орган из части тела, если он в ней находится.
ws-cmd-rmbodypart-success = Отделена часть тела { $entity }
ws-cmd-rmstorage-failed = Не удалось извлечь сущность из хранилища.
ws-cmd-rmmechanism-success = Извлечён орган { $entity }

ws-cmd-rolebanlist-args = Неверное количество аргументов. { $help }
ws-cmd-rolebanlist-boolean = Второй аргумент ({ $value }) должен быть true или false.
ws-cmd-rolebanlist-player = Не удалось найти игрока с таким именем или ID.
ws-cmd-rolebanlist-empty = Для этого игрока не найдено запретов на роли.
ws-cmd-rolebanlist-record = ID запрета: { $id }. Роли: { $roles }. Причина: { $reason }

ws-cmd-setoutfit-no-inventory = У целевой сущности нет инвентаря!

ws-cmd-solution-arguments =
    Недостаточно аргументов.
    { $help }
ws-cmd-solution-empty = У сущности нет ни одного раствора!
ws-cmd-solution-missing =
    У сущности нет раствора «{ $solution }». Доступные растворы:
    { $validSolutions }

ws-cmd-setsolutioncapacity-desc = Задаёт максимальный объём раствора.
ws-cmd-setsolutioncapacity-help = Использование: { $command } <ID сущности> <раствор> <новый максимальный объём>
ws-cmd-setsolutioncapacity-parse = Не удалось распознать новый максимальный объём.
ws-cmd-setsolutioncapacity-negative = Максимальный объём раствора не может быть отрицательным.

ws-cmd-setsolutiontemperature-desc = Задаёт температуру раствора.
ws-cmd-setsolutiontemperature-help = Использование: { $command } <ID сущности> <раствор> <новая температура>
ws-cmd-setsolutiontemperature-parse = Не удалось распознать новую температуру.
ws-cmd-setsolutiontemperature-nonpositive = Температура раствора должна быть больше нуля.

ws-cmd-setsolutionthermalenergy-desc = Задаёт тепловую энергию раствора.
ws-cmd-setsolutionthermalenergy-help = Использование: { $command } <ID сущности> <раствор> <новая тепловая энергия>
ws-cmd-setsolutionthermalenergy-parse = Не удалось распознать новое значение тепловой энергии.
ws-cmd-setsolutionthermalenergy-zero-capacity = Если теплоёмкость раствора равна нулю, его тепловая энергия тоже должна быть равна нулю.
ws-cmd-setsolutionthermalenergy-nonpositive = При положительной теплоёмкости раствора его тепловая энергия должна быть больше нуля.

ws-cmd-showghosts-desc = Показывает (true) или скрывает (false) находящихся в игре призраков и ревенантов.
ws-cmd-showghosts-help = { $command } <видимость>

ws-cmd-variantize-parse = Не удалось распознать идентификатор сущности «{ $euid }».
ws-cmd-variantize-not-grid = Сущность с ID «{ $euid }» не существует или не является гридом.

ws-cmd-warp-desc = Телепортирует вас в одну из заданных на карте точек.
ws-cmd-warp-help =
    { $command } <точка>
    Укажите название или ID точки телепортации на карте. Чтобы увидеть список доступных названий и ID, введите «?».
ws-cmd-warp-not-in-game = Вы не в игре!
ws-cmd-warp-location = Такой точки телепортации нет!
ws-cmd-warp-hint = <точка телепортации | ?>

ws-cmd-addstorage-desc = Помещает сущность в указанное хранилище.
ws-cmd-addstorage-help = Использование: { $command } <UID сущности> <UID хранилища>
ws-cmd-addstorage-not-storage = Не удалось поместить сущность в указанный объект. Он не является хранилищем.

ws-cmd-addreagent-desc = Добавляет реагент в раствор. Чтобы удалить реагент, укажите отрицательное количество.
ws-cmd-addreagent-help = Использование: { $command } <UID цели> <раствор> <реагент> <количество>
ws-cmd-addreagent-missing-args =
    Недостаточно аргументов.
    { $help }
ws-cmd-addreagent-no-solutions = У этой сущности нет растворов.
ws-cmd-addreagent-invalid-solution =
    У этой сущности нет раствора «{ $solution }». Доступные растворы:
    { $solutions }
ws-cmd-addreagent-unknown-reagent = Неизвестный прототип реагента.
ws-cmd-addreagent-invalid-quantity = Не удалось распознать количество реагента.

ws-cmd-adminlogbulk-desc = Добавляет в базу данных отладочные записи журнала.
ws-cmd-adminlogbulk-help = Использование: { $command } <количество> [параллельная запись: true/false]
ws-cmd-adminlogbulk-added = Добавлено записей в журнал: { $count }. Затрачено времени: { $elapsed } мс.

ws-cmd-clearbluespacelockerlinks-desc = Удаляет исходящие блюспейс-связи указанного хранилища. Входящие связи сохраняются.
ws-cmd-clearbluespacelockerlinks-help = Использование: { $command } <UID хранилища>
ws-cmd-linkbluespacelocker-desc = Создаёт блюспейс-связь между двумя хранилищами.
ws-cmd-linkbluespacelocker-help = Использование: { $command } <двусторонняя связь: true/false> <UID исходного хранилища> <UID целевого хранилища>

ws-cmd-loadgamemap-invalid-prototype = Для карты { $mapId } указан недопустимый прототип.
ws-cmd-loadgamemap-loaded = Загружено гридов: { $count }.
