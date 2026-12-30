catchable-component-success-self = Вы ловите { $item }!
catchable-component-success-others = { CAPITALIZE($catcher) } ловит { $item }!
catchable-component-fail-self = Вы не смогли поймать { $item }!
catchable-component-fail-others = { CAPITALIZE($catcher) } не { GENDER($catcher) ->
        [female] смогла
        [epicene] смогли
        [neuter] смогло
       *[other] смог
    } поймать { $item }!
