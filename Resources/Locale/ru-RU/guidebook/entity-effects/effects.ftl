-create-3rd-person =
    { $chance ->
        [1] Создаёт
        *[other] создать
    }

-cause-3rd-person =
    { $chance ->
        [1] Вызывает
        *[other] вызвать
    }

-satiate-3rd-person =
    { $chance ->
        [1] Насыщает
        *[other] насытить
    }

entity-effect-guidebook-spawn-entity =
    { $chance ->
        [1] Создаёт
        *[other] создать
    } { $amount ->
        [1] «{ $entname }»
        *[other] «{ $entname }» (×{ $amount })
    }

entity-effect-guidebook-destroy =
    { $chance ->
        [1] Уничтожает
        *[other] уничтожить
    } объект

entity-effect-guidebook-break =
    { $chance ->
        [1] Ломает
        *[other] сломать
    } объект

entity-effect-guidebook-explosion =
    { $chance ->
        [1] Вызывает
        *[other] вызвать
    } взрыв

entity-effect-guidebook-emp =
    { $chance ->
        [1] Вызывает
        *[other] вызвать
    } электромагнитный импульс

entity-effect-guidebook-flash =
    { $chance ->
        [1] Вызывает
        *[other] вызвать
    } ослепительную вспышку

entity-effect-guidebook-foam-area =
    { $chance ->
        [1] Создаёт
       *[other] создать
    } большое количество пены

entity-effect-guidebook-smoke-area =
    { $chance ->
        [1] Создаёт
       *[other] создать
    } большое количество дыма

entity-effect-guidebook-satiate =
    { $chance ->
        [1] Изменяет
        *[other] изменить
    } { $relative ->
        [1] уровень насыщения по шкале «{$type}»
        *[other] уровень насыщения по шкале «{$type}» с коэффициентом эффективности { NATURALFIXED($relative, 3) }
    }

entity-effect-guidebook-health-change =
    { $chance ->
        [1] { $healsordeals ->
                [heals] Лечит
                [deals] Наносит
                *[both] Изменяет здоровье на
            }
        *[other] { $healsordeals ->
                [heals] вылечить
                [deals] нанести
                *[both] изменить здоровье на
            }
    } { $changes }

entity-effect-guidebook-even-health-change =
    { $chance ->
        [1] { $healsordeals ->
                [heals] Равномерно лечит
                [deals] Равномерно наносит
                *[both] Равномерно изменяет здоровье на
            }
        *[other] { $healsordeals ->
                [heals] равномерно вылечить
                [deals] равномерно нанести
                *[both] равномерно изменить здоровье на
            }
    } { $changes }

entity-effect-guidebook-status-effect-old =
    { $type ->
        [update]{ $chance ->
                [1] Вызывает
                *[other] вызвать
            } эффект «{ LOC($key) }» минимум на { NATURALFIXED($time, 3) } { MANY("секунду", $time) } без накопления эффекта
        [add]   { $chance ->
                [1] Вызывает
                *[other] вызвать
            } эффект «{ LOC($key) }» минимум на { NATURALFIXED($time, 3) } { MANY("секунду", $time) } с накоплением эффекта
        [set]  { $chance ->
                [1] Вызывает
                *[other] вызвать
            } эффект «{ LOC($key) }» на { NATURALFIXED($time, 3) } { MANY("секунду", $time) } без накопления эффекта
        *[remove]{ $chance ->
                [1] Сокращает на
                *[other] сократить на
            } { NATURALFIXED($time, 3) } { MANY("секунду", $time) } длительность эффекта «{ LOC($key) }»
    }

entity-effect-guidebook-status-effect =
    { $type ->
        [update]{ $chance ->
                [1] Вызывает
                *[other] вызвать
            } эффект «{ $key }» минимум на { NATURALFIXED($time, 3) } { MANY("секунду", $time) } без накопления эффекта
        [add] { $chance ->
                [1] Вызывает
                *[other] вызвать
            } эффект «{ $key }» минимум на { NATURALFIXED($time, 3) } { MANY("секунду", $time) } с накоплением эффекта
        [set] { $chance ->
                [1] Вызывает
                *[other] вызвать
            } эффект «{ $key }» минимум на { NATURALFIXED($time, 3) } { MANY("секунду", $time) } без накопления эффекта
        *[remove] { $chance ->
                [1] Сокращает на
                *[other] сократить на
            } { NATURALFIXED($time, 3) } { MANY("секунду", $time) } длительность эффекта «{ $key }»
    } ({ $delay ->
        [0] немедленно
        *[other] с задержкой в { NATURALFIXED($delay, 3) } { MANY("секунду", $delay) }
    })

entity-effect-guidebook-status-effect-indef =
    { $type ->
        [update]{ $chance ->
                [1] Вызывает
                *[other] вызвать
            } бессрочный эффект «{ $key }»
        [add]   { $chance ->
                [1] Вызывает
                *[other] вызвать
            } бессрочный эффект «{ $key }»
        [set]  { $chance ->
                [1] Вызывает
                *[other] вызвать
            } бессрочный эффект «{ $key }»
        *[remove]{ $chance ->
                [1] Убирает
                *[other] убрать
            } эффект «{ $key }»
    } ({ $delay ->
        [0] мгновенно
        *[other] с задержкой в { NATURALFIXED($delay, 3) } { MANY("секунду", $delay) }
    })

entity-effect-guidebook-knockdown =
    { $type ->
        [update]{ $chance ->
                [1] Вызывает
                *[other] вызвать
            } эффект «{ LOC($key) }» минимум на { NATURALFIXED($time, 3) } { MANY("секунду", $time) } без накопления эффекта
        [add]   { $chance ->
                [1] Вызывает
                *[other] вызвать
            } нокдаун минимум на { NATURALFIXED($time, 3) } { MANY("секунду", $time) } с накоплением эффекта
        *[set]  { $chance ->
                [1] Вызывает
                *[other] вызвать
            } нокдаун минимум на { NATURALFIXED($time, 3) } { MANY("секунду", $time) } без накопления эффекта
        [remove]{ $chance ->
                [1] Сокращает на
                *[other] сократить на
            } { NATURALFIXED($time, 3) } { MANY("секунду", $time) } длительность нокдауна
    }

entity-effect-guidebook-set-solution-temperature-effect =
    { $chance ->
        [1] Устанавливает
        *[other] установить
    } температуру раствора точно на отметке { NATURALFIXED($temperature, 2) } К

entity-effect-guidebook-adjust-solution-temperature-effect =
    { $chance ->
        [1] { $deltasign ->
                [1] Нагревает
                *[-1] Охлаждает
            }
        *[other] { $deltasign ->
                [1] нагреть
                *[-1] охладить
            }
    } раствор { $deltasign ->
        [1] максимум до { NATURALFIXED($maxtemp, 2) } К
        *[-1] минимум до { NATURALFIXED($mintemp, 2) } К
    }

entity-effect-guidebook-adjust-reagent-reagent =
    { $chance ->
        [1] { $deltasign ->
                [1] Добавляет
                *[-1] Удаляет
            }
        *[other] { $deltasign ->
                [1] добавить
                *[-1] удалить
            }
    } { NATURALFIXED($amount, 2) } ед. реагента «{ $reagent }» { $deltasign ->
        [1] в раствор
        *[-1] из раствора
    }

entity-effect-guidebook-adjust-reagent-group =
    { $chance ->
        [1] { $deltasign ->
                [1] Добавляет
                *[-1] Удаляет
            }
        *[other] { $deltasign ->
                [1] добавить
                *[-1] удалить
            }
    } { NATURALFIXED($amount, 2) } ед. реагентов из группы { $group } { $deltasign ->
        [1] в раствор
        *[-1] из раствора
    }

entity-effect-guidebook-adjust-temperature =
    { $chance ->
        [1] { $deltasign ->
                [1] Добавляет
                *[-1] Удаляет
            }
        *[other] { $deltasign ->
                [1] добавить
                *[-1] удалить
            }
    } { POWERJOULES($amount) } тепла { $deltasign ->
        [1] в организм
        *[-1] из организма
    }

entity-effect-guidebook-chem-cause-disease =
    { $chance ->
        [1] Вызывает
        *[other] вызвать
    } болезнь «{ $disease }»

entity-effect-guidebook-chem-cause-random-disease =
    { $chance ->
        [1] Вызывает
        *[other] вызвать
    } одну из болезней — { $diseases }

entity-effect-guidebook-jittering =
    { $chance ->
        [1] Вызывает
        *[other] вызвать
    } дрожь

entity-effect-guidebook-clean-bloodstream =
    { $chance ->
        [1] Очищает
        *[other] очистить
    } кровеносную систему от других реагентов

entity-effect-guidebook-cure-disease =
    { $chance ->
        [1] Лечит
        *[other] вылечить
    } болезни

entity-effect-guidebook-eye-damage =
    { $chance ->
        [1] { $deltasign ->
                [1] Повреждает
                *[-1] Лечит
            }
        *[other] { $deltasign ->
                [1] повредить
                *[-1] вылечить
            }
    } глаза

entity-effect-guidebook-vomit =
    { $chance ->
        [1] Вызывает
        *[other] вызвать
    } рвоту

entity-effect-guidebook-create-gas =
    { $chance ->
        [1] Создаёт
        *[other] создать
    } { $moles } { RU-PLURAL($moles, "моль", "моля", "молей") } газа «{ $gas }»

entity-effect-guidebook-drunk =
    { $chance ->
        [1] Вызывает
        *[other] вызвать
    } опьянение

entity-effect-guidebook-electrocute = { $chance ->
        [1] { $stuns ->
                [true] Поражает током и оглушает
               *[false] Бьёт током
            }
       *[other] { $stuns ->
                [true] поразить током и оглушить
               *[false] ударить током
            }
    } на { NATURALFIXED($time, 3) } { MANY("секунду", $time) }

entity-effect-guidebook-emote =
    { $chance ->
        [1] Вызывает
        *[other] вызвать
    } у цели эмоцию «[bold][color=white]{ $emote }[/color][/bold]»

entity-effect-guidebook-extinguish-reaction =
    { $chance ->
        [1] Тушит
        *[other] потушить
    } огонь

entity-effect-guidebook-flammable-reaction =
    { $chance ->
        [1] Увеличивает
        *[other] увеличить
    } воспламеняемость

entity-effect-guidebook-ignite =
    { $chance ->
        [1] Поджигает
        *[other] поджечь
    } цель

entity-effect-guidebook-make-sentient =
    { $chance ->
        [1] Наделяет
        *[other] наделить
    } цель разумом

entity-effect-guidebook-make-polymorph =
    { $chance ->
        [1] Превращает
        *[other] превратить
    } цель в «{ $entityname }»

entity-effect-guidebook-modify-bleed-amount =
    { $chance ->
        [1] { $deltasign ->
                [1] Вызывает
                *[-1] Уменьшает
            }
        *[other] { $deltasign ->
                [1] вызвать
                *[-1] уменьшить
            }
    } кровотечение

entity-effect-guidebook-modify-blood-level =
    { $chance ->
        [1] { $deltasign ->
                [1] Увеличивает
                *[-1] Уменьшает
            }
        *[other] { $deltasign ->
                [1] увеличить
                *[-1] уменьшить
            }
    } объём крови

entity-effect-guidebook-paralyze =
    { $chance ->
        [1] Парализует
        *[other] парализовать
    } цель минимум на { NATURALFIXED($time, 3) } { MANY("секунду", $time) }

entity-effect-guidebook-movespeed-modifier =
    { $chance ->
        [1] Умножает
        *[other] умножить
    } скорость передвижения на { NATURALFIXED($sprintspeed, 3) } минимум на { NATURALFIXED($time, 3) } { MANY("секунду", $time) }

entity-effect-guidebook-reset-narcolepsy =
    { $chance ->
        [1] Временно предотвращает
        *[other] временно предотвратить
    } приступ нарколепсии

entity-effect-guidebook-wash-cream-pie-reaction =
    { $chance ->
        [1] Смывает
        *[other] смыть
    } кремовый пирог с лица

entity-effect-guidebook-cure-zombie-infection =
    { $chance ->
        [1] Лечит
        *[other] вылечить
    } развивающуюся зомби-инфекцию

entity-effect-guidebook-cause-zombie-infection =
    { $chance ->
        [1] Заражает
        *[other] заразить
    } зомби-вирусом

entity-effect-guidebook-innoculate-zombie-infection =
    { $chance ->
        [1] Лечит зомби-инфекцию и даёт
        *[other] вылечить зомби-инфекцию и дать
    } иммунитет к повторному заражению

entity-effect-guidebook-reduce-rotting =
    { $chance ->
        [1] Обращает
        *[other] обратить
    } разложение вспять на { NATURALFIXED($time, 3) } { MANY("секунду", $time) }

entity-effect-guidebook-area-reaction =
    { $chance ->
        [1] Вызывает
        *[other] вызвать
    } образование дыма или пены на { NATURALFIXED($duration, 3) } { MANY("секунду", $duration) }

entity-effect-guidebook-add-to-solution-reaction =
    { $chance ->
        [1] Добавляет
        *[other] добавить
    } реагент «{ $reagent }» во внутренний раствор объекта

entity-effect-guidebook-artifact-unlock =
    { $chance ->
        [1] Помогает
        *[other] помочь
    } разблокировать инопланетный артефакт.

entity-effect-guidebook-artifact-durability-restore =
    Восстанавливает { $restored } { RU-PLURAL($restored, "единицу", "единицы", "единиц") } прочности активных узлов инопланетного артефакта.

entity-effect-guidebook-plant-attribute =
    { $chance ->
        [1] Изменяет
        *[other] изменить
    } { $attribute } на { $positive ->
        [false] [color=red]{ $amount }[/color]
        *[true] [color=green]{ $amount }[/color]
    }

entity-effect-guidebook-plant-cryoxadone =
    { $chance ->
        [1] Омолаживает
        *[other] омолодить
    } растение в зависимости от его возраста и времени роста

entity-effect-guidebook-plant-phalanximine =
    { $chance ->
        [1] Восстанавливает
        *[other] восстановить
    } растению жизнеспособность, утраченную из-за мутации

entity-effect-guidebook-plant-diethylamine =
    { $chance ->
        [1] Повышает
        *[other] повысить
    } продолжительность жизни растения или его базовое здоровье. Шанс повышения каждого показателя — 10%

entity-effect-guidebook-plant-robust-harvest =
    { $chance ->
        [1] Повышает
        *[other] повысить
    } потенцию растения на { $increase } до предела в { $limit }. При достижении { $seedlesstreshold } растение перестаёт давать семена. Попытка повысить потенцию выше { $limit } с вероятностью 10% снизит урожайность

entity-effect-guidebook-plant-seeds-add =
    { $chance ->
        [1] Восстанавливает
        *[other] восстановить
    } семена растения

entity-effect-guidebook-plant-seeds-remove =
    { $chance ->
        [1] Убирает
        *[other] убрать
    } семена из растения

entity-effect-guidebook-plant-change-trait =
    { $chance ->
        [1] { $change ->
            [Add] Добавляет {$trait} в растение
            [Remove] Удаляет {$trait} из растения
            [Toggle] Переключает {$trait} в растении
            *[other] Изменяет {$trait} в растении
        }
        *[other] { $change ->
            [Add] добавить {$trait} в растение
            [Remove] удалить {$trait} из растения
            [Toggle] переключить {$trait} в растении
            *[other] изменить {$trait} в растении
        }
    }

entity-effect-guidebook-plant-mutate-exude-gasses =
    { $chance ->
        [1] Мутирует
        *[other] мутировать
    } выделение растением газов от {$minValue} до {$maxValue} молей

entity-effect-guidebook-plant-mutate-consume-gasses =
    { $chance ->
        [1] Мутирует
        *[other] мутировать
    } потребление растением газов от {$minValue} до {$maxValue} молей

entity-effect-guidebook-plant-mutate-chemicals =
    { $chance ->
        [1] Вызывает
        *[other] вызвать
    } мутацию растения, после которой оно вырабатывает { $name }

entity-effect-guidebook-add-reagent-to-bloodstream =
    { $chance ->
        [1] Вводит
        *[other] ввести
    } { $quantity } { $reagent } напрямую в кровоток

entity-effect-disarm =
    { $chance ->
        [1] Обезоруживает
        *[other] обезоружить
    } цель

entity-effect-guidebook-make-trap-in-container =
    { $chance ->
        [1] Заключает
        *[other] заключить
    } цель в { $entityname }
