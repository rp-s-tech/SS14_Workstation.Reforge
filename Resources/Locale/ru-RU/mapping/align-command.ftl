cmd-align-desc =
    Автоматически выравнивает закреплённые шлюзы, двери, пожарные шлюзы и другие объекты по соседним конструкциям.

    Чтобы проверить расположение объектов без их поворота, задайте параметру [dry run] значение true.
cmd-align-help = Usage: {$command} [MapID] [dry run?]
cmd-align-no-release = Эта команда недоступна в сборке RELEASE.
cmd-align-hint-id = MapID
cmd-align-hint-dry = Только проверка без поворота объектов?
cmd-align-feedback-none =
    { $dry ->
        [true] Пробный запуск. Совместимых с AlignerSystem сущностей не найдено!
       *[false] Совместимых с AlignerSystem сущностей не найдено!
    }
cmd-align-feedback-good =
    { $dry ->
        [true] Пробный запуск. Все объекты выровнены.
       *[false] Все объекты выровнены.
    }
cmd-align-feedback =
    { $dry ->
        [true] Пробный запуск. Найдено невыровненных объектов: { $fixed }.
       *[false] Найдено и выровнено объектов: { $fixed }.
    }
