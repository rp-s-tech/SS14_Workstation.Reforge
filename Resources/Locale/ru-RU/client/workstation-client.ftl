# Заметки администрации
ws-client-notes-player-error = <Ошибка>
ws-client-notes-admin-error = [{ generic-error }]
ws-client-notes-unknown-round = Раунд неизвестен
ws-client-notes-rounds =
    { $count ->
        [1] Раунд { $rounds }
       *[other] Раунды { $rounds }
    }
ws-client-notes-playtime = { $hours } ч
ws-client-notes-expiry = { $days } дн. { $time }
ws-client-notes-missing-roles = Ошибка: нет данных о заблокированных ролях
ws-client-notes-ban-for = на
ws-client-notes-type =
    { $type ->
        [Note] { admin-note-editor-type-note }
        [Watchlist] { admin-note-editor-type-watchlist }
        [Message] { admin-note-editor-type-message }
        [ServerBan] Бан на сервере
        [RoleBan] Бан на роли
       *[other] { $type }
    }
ws-client-notes-severity =
    { $severity ->
        [None] { admin-note-editor-severity-none }
        [Minor] Низкая
        [Medium] Средняя
        [High] Высокая
       *[other] { $severity }
    }

# Фильтр по важности
ws-client-logs-impact =
    { $impact ->
        [Low] Низкая
        [Medium] Средняя
        [High] Высокая
        [Extreme] Критическая
       *[other] { $impact }
    }

# Сокращения слов «Наследовать» и «Удалено»
ws-client-permissions-inherit-short = Н
ws-client-entity-deleted-short = У

# Оверлей считывателей доступа
ws-client-access-disabled = -Отключено
ws-client-access-set = +Набор
ws-client-access-unrestricted = +Без ограничений
ws-client-access-key = +Ключ
ws-client-access-tag = -Метка

# Отладочный оверлей атмосферы
ws-client-atmos-no-air = нет воздуха
ws-client-atmos-no-group = нет
ws-client-atmos-moles = Молей: { $moles }
ws-client-atmos-temperature = Температура: { $temperature }
ws-client-atmos-excited = Группа возбуждения: { $group }
ws-client-atmos-space = Космос: { $state }
ws-client-atmos-map = Атмосфера карты: { $state }
ws-client-atmos-no-grid = Вне грида: { $state }
ws-client-atmos-immutable = Неизменяемый состав: { $state }

# Уровни подписки
ws-client-credits-nuclear-operative = Ядерный оперативник
ws-client-credits-syndicate-agent = Агент Синдиката
ws-client-credits-revolutionary = Революционер

# Авторы, см. Resources/Credits/*.txt
ws-client-credits-ss13 =
    Благодарим команды Goonstation, /tg/station, Baystation12, CEV-Eris, /vg/station и многих других за создание и поддержку этой замечательной игры.
    Многие графические материалы взяты из различных сборок SS13 на условиях лицензии CC-BY-SA-3.0. Материалы Goonstation распространяются на условиях лицензии CC-BY-SA-NC-3.0.
ws-client-credits-original-remake =
    За создание и выпуск оригинального ремейка, который лёг в основу нашего проекта, благодарим
    Edad, Hamshot (Ben Guilbert), Keelin, Nannek (тот ещё засранец), Nyxation (Tyler Merta), Ostaf, Supernorn (Adam Riches), Synchronic (Joseph Riches), Tan Teck Weng, Volundr
ws-client-credits-in-memoriam =
    { "" }[color=white][bold]ArcLumin[/bold][/color] — 8 марта 2017 года
    { "" }[color=white][bold]OrdoDictionary[/bold][/color] — 26 августа 2020 года
    { "" }[color=white][bold]DrSingh[/bold][/color] — 5 сентября 2022 года
    { "" }[color=white][bold]Desolane900[/bold][/color] — около 2023 года, точная дата неизвестна
    { "" }[color=white][bold]PWNRA[/bold][/color], A. A. 'Gramps' Silverton — около 2025 года, точная дата неизвестна
    { "" }[color=white][bold]Honkertron[/bold][/color] — дата неизвестна
    { "" }[color=white][bold]Quanteey[/bold][/color] — около 2025 года, точная дата неизвестна
ws-client-credits-special-thanks =
    Exadv1 — за создание Space Station 13.
    Всем, кто делится отзывами и поддерживает наше сообщество.
    { "" }[color=white]Вам[/color], без кого всё это не имело бы смысла.

# Палитра Advanced
ws-client-palette-advanced = Расширенная
ws-client-palette-advanced-commandlight = Командование — светлый
ws-client-palette-advanced-commandmedium = Командование — средний
ws-client-palette-advanced-commanddark = Командование — тёмный
ws-client-palette-advanced-commandblack = Командование — самый тёмный
ws-client-palette-advanced-securitylight = Служба безопасности — светлый
ws-client-palette-advanced-securitymedium = Служба безопасности — средний
ws-client-palette-advanced-securitydark = Служба безопасности — тёмный
ws-client-palette-advanced-securityblack = Служба безопасности — самый тёмный
ws-client-palette-advanced-medicallight = Медицинский отдел — светлый
ws-client-palette-advanced-medicalmedium = Медицинский отдел — средний
ws-client-palette-advanced-medicaldark = Медицинский отдел — тёмный
ws-client-palette-advanced-medicalblack = Медицинский отдел — самый тёмный
ws-client-palette-advanced-engineeringlight = Инженерный отдел — светлый
ws-client-palette-advanced-engineeringmedium = Инженерный отдел — средний
ws-client-palette-advanced-engineeringdark = Инженерный отдел — тёмный
ws-client-palette-advanced-engineeringblack = Инженерный отдел — самый тёмный
ws-client-palette-advanced-sciencelight = Научный отдел — светлый
ws-client-palette-advanced-sciencemedium = Научный отдел — средний
ws-client-palette-advanced-sciencedark = Научный отдел — тёмный
ws-client-palette-advanced-scienceblack = Научный отдел — самый тёмный
ws-client-palette-advanced-cargolight = Снабжение — светлый
ws-client-palette-advanced-cargomedium = Снабжение — средний
ws-client-palette-advanced-cargodark = Снабжение — тёмный
ws-client-palette-advanced-cargoblack = Снабжение — самый тёмный
ws-client-palette-advanced-salvagelight = Утилизаторы — светлый
ws-client-palette-advanced-salvagemedium = Утилизаторы — средний
ws-client-palette-advanced-salvagedark = Утилизаторы — тёмный
ws-client-palette-advanced-salvageblack = Утилизаторы — самый тёмный
ws-client-palette-advanced-servicelight = Сервис — светлый
ws-client-palette-advanced-servicemedium = Сервис — средний
ws-client-palette-advanced-servicedark = Сервис — тёмный
ws-client-palette-advanced-serviceblack = Сервис — самый тёмный
ws-client-palette-advanced-neutrallight = Нейтральный — светлый
ws-client-palette-advanced-neutralmedium = Нейтральный — средний
ws-client-palette-advanced-neutraldark = Нейтральный — тёмный
ws-client-palette-advanced-neutralblack = Нейтральный — самый тёмный

# Палитра KoboldColors
ws-client-palette-koboldcolors = Окраска кобольдов
ws-client-palette-koboldcolors-foresta = Лесной A
ws-client-palette-koboldcolors-forestb = Лесной B
ws-client-palette-koboldcolors-forestc = Лесной C
ws-client-palette-koboldcolors-forestd = Лесной D
ws-client-palette-koboldcolors-foreste = Лесной E
ws-client-palette-koboldcolors-forestf = Лесной F
ws-client-palette-koboldcolors-deserta = Пустынный A
ws-client-palette-koboldcolors-desertb = Пустынный B
ws-client-palette-koboldcolors-desertc = Пустынный C
ws-client-palette-koboldcolors-desertd = Пустынный D
ws-client-palette-koboldcolors-deserte = Пустынный E
ws-client-palette-koboldcolors-desertf = Пустынный F
ws-client-palette-koboldcolors-swampa = Болотный A
ws-client-palette-koboldcolors-swampb = Болотный B
ws-client-palette-koboldcolors-swampc = Болотный C
ws-client-palette-koboldcolors-swampd = Болотный D
ws-client-palette-koboldcolors-swampe = Болотный E
ws-client-palette-koboldcolors-swampf = Болотный F
ws-client-palette-koboldcolors-cavea = Пещерный A
ws-client-palette-koboldcolors-caveb = Пещерный B
ws-client-palette-koboldcolors-cavec = Пещерный C
ws-client-palette-koboldcolors-caved = Пещерный D
ws-client-palette-koboldcolors-cavee = Пещерный E
ws-client-palette-koboldcolors-cavef = Пещерный F
ws-client-palette-koboldcolors-technired = Техно — красный
ws-client-palette-koboldcolors-techniorange = Техно — оранжевый
ws-client-palette-koboldcolors-technigreen = Техно — зелёный
ws-client-palette-koboldcolors-techniblue = Техно — синий
ws-client-palette-koboldcolors-technicyan = Техно — бирюзовый
ws-client-palette-koboldcolors-technipurple = Техно — фиолетовый
ws-client-palette-koboldcolors-technifuchsia = Техно — фуксия

# Палитра KoboldHornColors
ws-client-palette-koboldhorncolors = Рога кобольдов
ws-client-palette-koboldhorncolors-horna = Роговой A
ws-client-palette-koboldhorncolors-hornb = Роговой B
ws-client-palette-koboldhorncolors-hornc = Роговой C

# Палитра ScurretColors
ws-client-palette-scurretcolors = Окраска слизеньков
ws-client-palette-scurretcolors-normal = Обычный
ws-client-palette-scurretcolors-innocent = Невинный
ws-client-palette-scurretcolors-angry = Злой
ws-client-palette-scurretcolors-perceptive = Наблюдательный
ws-client-palette-scurretcolors-eldritch = Жуткий
ws-client-palette-scurretcolors-fat = Толстый
ws-client-palette-scurretcolors-violent = Агрессивный
ws-client-palette-scurretcolors-speedy = Шустрый
ws-client-palette-scurretcolors-mutated = Мутировавший
ws-client-palette-scurretcolors-damned = Проклятый

# Палитра Departmental
ws-client-palette-departmental = Отделы
ws-client-palette-departmental-command = Командование
ws-client-palette-departmental-medical = Медицинский отдел
ws-client-palette-departmental-service = Сервис
ws-client-palette-departmental-engineering = Инженерный отдел
ws-client-palette-departmental-security = Служба безопасности
ws-client-palette-departmental-bar = Бар
ws-client-palette-departmental-science = Научный отдел
ws-client-palette-departmental-cargo = Снабжение
ws-client-palette-departmental-janitor = Уборщик
ws-client-palette-departmental-chemistry = Химия
ws-client-palette-departmental-virology = Вирусология
ws-client-palette-departmental-atmospherics = Атмосфера
ws-client-palette-departmental-salvage = Утилизаторы
ws-client-palette-departmental-neutral = Нейтральный
ws-client-palette-departmental-neutrallight = Нейтральный светлый

# Палитра Emagged
ws-client-palette-emagged = Взломанная
ws-client-palette-emagged-red = Красный
ws-client-palette-emagged-orange = Оранжевый
ws-client-palette-emagged-yellow = Жёлтый
ws-client-palette-emagged-lime = Лаймовый
ws-client-palette-emagged-bright-blue = Ярко-синий
ws-client-palette-emagged-cyan = Бирюзовый
ws-client-palette-emagged-purple = Фиолетовый

# Палитра Rainbow
ws-client-palette-rainbow = Радуга
ws-client-palette-rainbow-blue = Синий
ws-client-palette-rainbow-red = Красный
ws-client-palette-rainbow-pink = Розовый
ws-client-palette-rainbow-brown = Коричневый
ws-client-palette-rainbow-green = Зелёный
ws-client-palette-rainbow-cyan = Бирюзовый
ws-client-palette-rainbow-yellow = Жёлтый

# Палитра Sixteen
ws-client-palette-sixteen = Шестнадцать цветов
ws-client-palette-sixteen-black = Чёрный
ws-client-palette-sixteen-red = Красный
ws-client-palette-sixteen-green = Зелёный
ws-client-palette-sixteen-brown = Коричневый
ws-client-palette-sixteen-blue = Синий
ws-client-palette-sixteen-purple = Фиолетовый
ws-client-palette-sixteen-cyan = Бирюзовый
ws-client-palette-sixteen-light-gray = Светло-серый
ws-client-palette-sixteen-gray = Серый
ws-client-palette-sixteen-pink = Розовый
ws-client-palette-sixteen-lime = Лаймовый
ws-client-palette-sixteen-yellow = Жёлтый
ws-client-palette-sixteen-light-blue = Голубой
ws-client-palette-sixteen-magenta = Пурпурный
ws-client-palette-sixteen-orange = Оранжевый
ws-client-palette-sixteen-white = Белый

# Палитра Material
ws-client-palette-material = Материальный дизайн
ws-client-palette-material-red = Красный
ws-client-palette-material-red-darken-2 = Красный — затемнение 2
ws-client-palette-material-red-accent-2 = Красный — акцент 2
ws-client-palette-material-purple = Фиолетовый
ws-client-palette-material-purple-accent-2 = Фиолетовый — акцент 2
ws-client-palette-material-purple-accent-4 = Фиолетовый — акцент 4
ws-client-palette-material-blue = Синий
ws-client-palette-material-blue-lighten-2 = Синий — осветление 2
ws-client-palette-material-blue-darken-2 = Синий — затемнение 2
ws-client-palette-material-cyan = Бирюзовый
ws-client-palette-material-cyan-lighten-2 = Бирюзовый — осветление 2
ws-client-palette-material-cyan-darken-2 = Бирюзовый — затемнение 2
ws-client-palette-material-cyan-accent-2 = Бирюзовый — акцент 2
ws-client-palette-material-cyan-accent-4 = Бирюзовый — акцент 4
ws-client-palette-material-teal = Сине-зелёный
ws-client-palette-material-teal-lighten-2 = Сине-зелёный — осветление 2
ws-client-palette-material-teal-accent-2 = Сине-зелёный — акцент 2
ws-client-palette-material-teal-accent-4 = Сине-зелёный — акцент 4
ws-client-palette-material-green = Зелёный
ws-client-palette-material-green-darken-2 = Зелёный — затемнение 2
ws-client-palette-material-green-accent-2 = Зелёный — акцент 2
ws-client-palette-material-green-accent-4 = Зелёный — акцент 4
ws-client-palette-material-lime = Лаймовый
ws-client-palette-material-lime-darken-2 = Лаймовый — затемнение 2
ws-client-palette-material-lime-accent-2 = Лаймовый — акцент 2
ws-client-palette-material-lime-accent-4 = Лаймовый — акцент 4
ws-client-palette-material-amber = Янтарный
ws-client-palette-material-amber-lighten-2 = Янтарный — осветление 2
ws-client-palette-material-amber-darken-2 = Янтарный — затемнение 2
ws-client-palette-material-amber-accent-2 = Янтарный — акцент 2
ws-client-palette-material-amber-accent-4 = Янтарный — акцент 4

# Палитра ChatNames
ws-client-palette-chatnames = Имена в чате
ws-client-palette-chatnames-ploink = Розовеньк
ws-client-palette-chatnames-ourple = Фиолетовеньк
ws-client-palette-chatnames-us-navy = ВМС США
ws-client-palette-chatnames-yet-another-blue = Ещё один синий
ws-client-palette-chatnames-cyan = Бирюзовый
ws-client-palette-chatnames-fake-color = Ненастоящий цвет
ws-client-palette-chatnames-green = Зелёный
ws-client-palette-chatnames-you-wish-you-were-green = Мечтаешь быть зелёным
ws-client-palette-chatnames-piss = Моча
ws-client-palette-chatnames-orange = Оранжевый
ws-client-palette-chatnames-the-orange-she-tells-you-not-to-worry-about = Тот оранжевый, о котором она просила не волноваться
ws-client-palette-chatnames-red = Красный
