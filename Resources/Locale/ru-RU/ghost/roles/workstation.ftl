ws-roles-ghost-unknown-name = Неизвестная роль
ws-roles-ghost-unknown-description = Описание неизвестно.

ws-roles-ghost-roles-desc = Открывает окно выбора роли призрака.
ws-roles-ghost-roles-client-only = Окно ролей призраков можно открыть только в клиенте.

ws-roles-ghost-make-desc = Превращает сущность в роль призрака.
ws-roles-ghost-make-help = Использование: { $command } <UID сущности> <название> <описание> [<правила>]
ws-roles-ghost-created = Сущность «{ $name }» теперь доступна как роль призрака.

ws-roles-ghost-invalid-args =
    Неверное количество аргументов.
    { $help }
ws-roles-ghost-invalid-uid = «{ $uid }» — недопустимый UID сущности.
ws-roles-ghost-entity-not-found = Сущность с UID { $uid } не найдена.
ws-roles-ghost-has-mind = У сущности «{ $name }» с UID { $uid } уже есть разум.
ws-roles-ghost-has-component = У сущности «{ $name }» с UID { $uid } уже есть компонент { $component }.

ws-roles-ghost-raffle-desc = Создаёт для сущности роль призрака, которую разыграют в лотерее.
ws-roles-ghost-raffle-help =
    Использование: { $command } <UID сущности> <название> <описание> (<прототип настроек> | <начальная длительность> <продление при входе> <максимальная длительность>) [<правила>]
    Время указывается в секундах.
ws-roles-ghost-raffle-invalid-settings = Прототип настроек лотереи «{ $settings }» не найден. Доступные варианты: { $options }
ws-roles-ghost-raffle-invalid-duration = Укажите начальную и максимальную длительность лотереи целыми числами больше нуля. Продление при входе может быть равно нулю.
ws-roles-ghost-raffle-initial-too-long = Начальная длительность лотереи не должна превышать максимальную.
ws-roles-ghost-raffle-created = Роль призрака для сущности «{ $name }» будет разыграна в лотерее.
