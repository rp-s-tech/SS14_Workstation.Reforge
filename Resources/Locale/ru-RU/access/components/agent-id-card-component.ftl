agent-id-new =
    { CAPITALIZE($card) } { $number ->
        [0] не дала новых доступов
       *[other] дала { $number } { RU-PLURAL($number, "новый доступ", "новых доступа", "новых доступов") }
    }.
agent-id-open-ui-verb = Настроить
agent-id-ui-menu-title = Меню ID-карты
agent-id-ui-tab-settings = Настройки
agent-id-ui-tab-job-icons = Иконка должности
agent-id-ui-input-name = Имя:
agent-id-ui-input-job = Должность:
agent-id-ui-os = Nuke#OS ™
agent-id-ui-os-flavor = Когда возникают сомнения, никто не задает вопросов миму.
agent-id-ui-footer-flavor-left = Просто обычная ID карта, тут не на что смотреть
agent-id-ui-footer-flavor-right = v2.0
