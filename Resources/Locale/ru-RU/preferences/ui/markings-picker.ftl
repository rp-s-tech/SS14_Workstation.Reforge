markings-search = Поиск
-markings-selection = { $selectable ->
    [0] Вы выбрали все доступные черты.
    [1] Можно выбрать ещё одну черту.
   *[other] Можно выбрать ещё { $selectable } { RU-PLURAL($selectable, "черту", "черты", "черт") }.
}
markings-limits = { $required ->
    [true] { $count ->
            [-1] Выберите хотя бы одну черту.
            [0] Требуется выбрать черту, но ни одна недоступна. Это ошибка.
            [1] Выберите одну черту.
           *[other] Выберите хотя бы одну черту. Максимум — { $count } { RU-PLURAL($count, "черта", "черты", "черт") }. { $selectable ->
                    [0] Вы выбрали все доступные черты.
                   *[other] Можно выбрать ещё { $selectable } { RU-PLURAL($selectable, "черту", "черты", "черт") }.
                }
        }
   *[false] { $count ->
            [-1] Выберите любое количество черт.
            [0] Выбор черт недоступен.
            [1] Можно выбрать одну черту.
           *[other] Максимум — { $count } { RU-PLURAL($count, "черта", "черты", "черт") }. { $selectable ->
                    [0] Вы выбрали все доступные черты.
                   *[other] Можно выбрать ещё { $selectable } { RU-PLURAL($selectable, "черту", "черты", "черт") }.
                }
        }
}
markings-reorder = Изменить порядок черт
humanoid-marking-modifier-respect-limits = Учитывать лимиты
humanoid-marking-modifier-respect-group-sex = Учитывать ограничения по группе и полу
humanoid-marking-modifier-base-layers = Базовый слой
humanoid-marking-modifier-enable = Включить
humanoid-marking-modifier-prototype-id = ID прототипа:
markings-organ-Torso = Туловище
markings-organ-Head = Голова
markings-organ-ArmLeft = Левая рука
markings-organ-ArmRight = Правая рука
markings-organ-HandRight = Правая кисть
markings-organ-HandLeft = Левая кисть
markings-organ-LegLeft = Левая нога
markings-organ-LegRight = Правая нога
markings-organ-FootLeft = Левая стопа
markings-organ-FootRight = Правая стопа
markings-organ-Eyes = Глаза
markings-layer-Special = Особое
markings-layer-Tail = Хвост
markings-layer-Tail-Moth = Крылья
markings-layer-Hair = Волосы
markings-layer-FacialHair = Волосы на лице
markings-layer-UndergarmentTop = Майка
markings-layer-UndergarmentBottom = Трусы
markings-layer-Chest = Грудь
markings-layer-Head = Голова
markings-layer-Snout = Морда
markings-layer-SnoutCover = Покров морды
markings-layer-HeadSide = Голова (Бок)
markings-layer-HeadTop = Голова (Верх)
markings-layer-Eyes = Глаза
markings-layer-OverEyes = Поверх глаз
markings-layer-RArm = Правая рука
markings-layer-LArm = Левая рука
markings-layer-RHand = Правая кисть
markings-layer-LHand = Левая кисть
markings-layer-RLeg = Правая нога
markings-layer-LLeg = Левая нога
markings-layer-RFoot = Правая стопа
markings-layer-LFoot = Левая стопа
markings-layer-Overlay = Наложение
markings-layer-TailOverlay = Наложение на хвост
