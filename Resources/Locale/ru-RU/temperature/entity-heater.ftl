-entity-heater-setting-name =
    { $setting ->
        [off] выключен
        [low] слабый
        [medium] средний
        [high] сильный
       *[other] неизвестен
    }
entity-heater-examined = Нагрев — { $setting ->
        [off] [color=gray]{ -entity-heater-setting-name(setting: "off") }[/color]
        [low] [color=yellow]{ -entity-heater-setting-name(setting: "low") }[/color]
        [medium] [color=orange]{ -entity-heater-setting-name(setting: "medium") }[/color]
        [high] [color=red]{ -entity-heater-setting-name(setting: "high") }[/color]
       *[other] [color=purple]{ -entity-heater-setting-name(setting: "other") }[/color]
    }.
entity-heater-switch-setting = { $setting ->
        [off] Выключить нагрев
        [low] Включить слабый нагрев
        [medium] Включить средний нагрев
        [high] Включить сильный нагрев
       *[other] Переключить нагрев
    }
entity-heater-switched-setting = { $setting ->
        [off] Нагрев выключен.
        [low] Включён слабый нагрев.
        [medium] Включён средний нагрев.
        [high] Включён сильный нагрев.
       *[other] Режим нагрева неизвестен.
    }
