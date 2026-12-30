shared-solution-container-component-on-examine-main-text = Внутри { $chemCount ->
    [1] одно вещество.
   *[other] смесь веществ.
} Содержимое [color={ $color }]{ $desc }[/color], цвет — [color={ $color }]{ $colorName }[/color].
examinable-solution-has-recognizable-chemicals = Различимые вещества в растворе — { $recognizedString }.
examinable-solution-recognized = [color={ $color }]{ $chemical }[/color]
examinable-solution-on-examine-volume = Ёмкость { $fillLevel ->
    [exact] содержит [color=white]{ $current }/{ $max } ед[/color].
    *[other] [bold]{ -solution-vague-fill-level(fillLevel: $fillLevel) }[/bold].
}
examinable-solution-on-examine-volume-no-max = Ёмкость { $fillLevel ->
    [exact] содержит [color=white]{ $current } ед[/color].
    *[other] [bold]{ -solution-vague-fill-level(fillLevel: $fillLevel) }[/bold].
}
examinable-solution-on-examine-volume-puddle = Лужа { $fillLevel ->
    [exact] содержит [color=white]{ $current } ед[/color].
    [full] огромная и продолжает растекаться!
    [mostlyfull] огромная и продолжает растекаться!
    [halffull] глубокая и растекается.
    [halfempty] очень глубокая.
    *[mostlyempty] собирается в одном месте.
    [empty] распадается на мелкие лужицы.
}
-solution-vague-fill-level =
    { $fillLevel ->
        [full] [color=white]заполнена[/color]
        [mostlyfull] [color=#DFDFDF]почти заполнена[/color]
        [halffull] [color=#C8C8C8]полуполная[/color]
        [halfempty] [color=#C8C8C8]полупустая[/color]
        [mostlyempty] [color=#A4A4A4]почти пустая[/color]
        *[empty] [color=gray]пустая[/color]
    }
