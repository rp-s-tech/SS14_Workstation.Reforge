contraband-examine-text-Minor =
    { $type ->
        *[item] [color={ $color }]Этот предмет считается мелкой контрабандой.[/color]
        [reagent] [color={ $color }]Этот реагент считается мелкой контрабандой.[/color]
    }
contraband-examine-text-Restricted =
    { $type ->
        *[item] [color={ $color }]Этот предмет разрешён только сотрудникам определённых отделов.[/color]
        [reagent] [color={ $color }]Этот реагент разрешён только сотрудникам определённых отделов.[/color]
    }
contraband-examine-text-Restricted-department =
    { $type ->
        *[item] [color={ $color }]Этот предмет могут использовать только сотрудники следующих отделов: { $departments }. В остальных случаях он может считаться контрабандой.[/color]
        [reagent] [color={ $color }]Этот реагент могут использовать только сотрудники следующих отделов: { $departments }. В остальных случаях он может считаться контрабандой.[/color]
    }
contraband-examine-text-Major =
    { $type ->
        *[item] [color={ $color }]Этот предмет считается крупной контрабандой.[/color]
        [reagent] [color={ $color }]Этот реагент считается крупной контрабандой.[/color]
    }
contraband-examine-text-GrandTheft =
    { $type ->
        *[item] [color={ $color }]Этот предмет особенно ценен для агентов Синдиката![/color]
        [reagent] [color={ $color }]Этот реагент особенно ценен для агентов Синдиката![/color]
    }
contraband-examine-text-Highly-Illegal =
    { $type ->
        *[item] [color={ $color }]Этот предмет — строго запрещённая контрабанда![/color]
        [reagent] [color={ $color }]Этот реагент — строго запрещённая контрабанда![/color]
    }
contraband-examine-text-Syndicate =
    { $type ->
        *[item] [color={ $color }]Этот предмет — строго запрещённая контрабанда Синдиката![/color]
        [reagent] [color={ $color }]Этот реагент — строго запрещённая контрабанда Синдиката![/color]
    }
contraband-examine-text-Magical =
    { $type ->
        *[item] [color={ $color }]Этот предмет — строго запрещённая магическая контрабанда![/color]
        [reagent] [color={ $color }]Этот реагент — строго запрещённая магическая контрабанда![/color]
    }
contraband-examine-text-avoid-carrying-around = [color=red][italic]Вам, вероятно, не стоит носить его с собой без веской причины.[/italic][/color]
contraband-examine-text-in-the-clear = [color=green][italic]Вы должны быть чисты, чтобы носить этот предмет на виду.[/italic][/color]
contraband-examinable-verb-text = Легальность
contraband-examinable-verb-message = Проверить легальность этого предмета.
contraband-department-plural = { $department }
contraband-job-plural = { $job }
