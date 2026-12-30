entity-condition-guidebook-total-damage =
    { $max ->
        [2147483648] у цели не менее { NATURALFIXED($min, 2) } ед. суммарного урона
       *[other]
            { $min ->
                [0] у цели не более { NATURALFIXED($max, 2) } ед. суммарного урона
               *[other] у цели от { NATURALFIXED($min, 2) } до { NATURALFIXED($max, 2) } ед. суммарного урона
            }
    }

entity-condition-guidebook-type-damage =
    { $max ->
        [2147483648] у цели не менее { NATURALFIXED($min, 2) } ед. урона типа «{ $type }»
       *[other]
            { $min ->
                [0] у цели не более { NATURALFIXED($max, 2) } ед. урона типа «{ $type }»
               *[other] у цели от { NATURALFIXED($min, 2) } до { NATURALFIXED($max, 2) } ед. урона типа «{ $type }»
            }
    }

entity-condition-guidebook-group-damage =
    { $max ->
        [2147483648] у цели не менее { NATURALFIXED($min, 2) } ед. урона группы «{ $type }»
       *[other]
            { $min ->
                [0] у цели не более { NATURALFIXED($max, 2) } ед. урона группы «{ $type }»
               *[other] у цели от { NATURALFIXED($min, 2) } до { NATURALFIXED($max, 2) } ед. урона группы «{ $type }»
            }
    }

entity-condition-guidebook-total-satiation =
    { $max ->
        [2147483648] у цели не менее { NATURALFIXED($min, 2) } ед. по показателю «{ $type }»
        *[other] { $min ->
                [0] у цели не более { NATURALFIXED($max, 2) } ед. по показателю «{ $type }»
                *[other] у цели от { NATURALFIXED($min, 2) } до { NATURALFIXED($max, 2) } ед. по показателю «{ $type }»
            }
    }

entity-condition-guidebook-reagent-threshold =
    { $max ->
        [2147483648] содержится не менее { NATURALFIXED($min, 2) } ед. реагента «{ $reagent }»
       *[other]
            { $min ->
                [0] содержится не более { NATURALFIXED($max, 2) } ед. реагента «{ $reagent }»
               *[other] содержится от { NATURALFIXED($min, 2) } до { NATURALFIXED($max, 2) } ед. реагента «{ $reagent }»
            }
    }

entity-condition-guidebook-mob-state-condition =
    пациент { $state ->
        [alive] жив
        [critical] в критическом состоянии
        [dead] мёртв
        *[other] в состоянии «{ $state }»
    }

entity-condition-guidebook-job-condition = должность цели — { $job }

entity-condition-guidebook-solution-temperature =
    температура раствора составляет { $max ->
        [2147483648] не менее { NATURALFIXED($min, 2) } К
       *[other]
            { $min ->
                [0] не более { NATURALFIXED($max, 2) } К
               *[other] от { NATURALFIXED($min, 2) } К до { NATURALFIXED($max, 2) } К
            }
    }

entity-condition-guidebook-body-temperature =
    температура тела составляет { $max ->
        [2147483648] не менее { NATURALFIXED($min, 2) } К
       *[other]
            { $min ->
                [0] не более { NATURALFIXED($max, 2) } К
               *[other] от { NATURALFIXED($min, 2) } К до { NATURALFIXED($max, 2) } К
            }
    }

entity-condition-guidebook-organ-type =
    тип метаболизма { $shouldhave ->
        [true] соответствует
        *[false] не соответствует
    } категории «{ $name }»

entity-condition-guidebook-has-tag =
    цель { $invert ->
        [true] не имеет
       *[false] имеет
    } метку { $tag }

entity-condition-guidebook-this-reagent = этот реагент

entity-condition-guidebook-breathing =
    цель { $isBreathing ->
        [true] дышит нормально
       *[false] задыхается
    }

entity-condition-guidebook-internals = цель { $usingInternals ->
    [true] использует баллон с газом
    *[false] дышит атмосферным воздухом
    }

entity-condition-guidebook-mouth-uncovered-condition =
    у существа не прикрыт рот

entity-condition-guidebook-bloodlevel =
    { $max ->
        [2147483648] у цели осталось не менее {NATURALFIXED($min, 2)}% крови
        *[other] { $min ->
                    [0] у цели осталось не более {NATURALFIXED($max, 2)}% крови
                    *[other] у цели осталось от {NATURALFIXED($min, 2)}% до {NATURALFIXED($max, 2)}% крови
                 }
    }
