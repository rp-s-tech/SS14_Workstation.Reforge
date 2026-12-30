injector-volume-transfer-label = Объём: [color=white]{ $currentVolume }/{ $totalVolume } ед.[/color]
    Режим: [color=white]{ $modeString }[/color] ([color=white]{ $transferVolume } ед.[/color])
injector-volume-label = Объём: [color=white]{ $currentVolume }/{ $totalVolume } ед.[/color]
    Режим: [color=white]{ $modeString }[/color]
injector-toggle-verb-text = Переключить режим инъектора
injector-component-inject-mode-name = введение
injector-component-draw-mode-name = забор
injector-component-dynamic-mode-name = динамический
injector-component-mode-changed-text = Выбран режим «{ $mode }»!
injector-component-transfer-success-message = Вы переливаете { $amount } ед. в { $target }.
injector-component-transfer-success-message-self = Вы переливаете в себя { $amount } ед.
injector-component-inject-success-message = Вы вводите { $amount } ед. в { $target }!
injector-component-inject-success-message-self = Вы вводите себе { $amount } ед.!
injector-component-draw-success-message = Вы набираете { $amount } ед. из { $target }.
injector-component-draw-success-message-self = Вы берёте у себя пробу объёмом { $amount } ед.
injector-component-target-already-full-message = { CAPITALIZE($target) } { GENDER($target) ->
    [male] уже полон
    [female] уже полна
    [epicene] уже полны
   *[neuter] уже полно
    }!
injector-component-target-already-full-message-self = Вы уже полны!
injector-component-target-is-empty-message = { CAPITALIZE($target) } { GENDER($target) ->
    [male] пуст
    [female] пуста
    [epicene] пусты
   *[neuter] пусто
    }!
injector-component-target-is-empty-message-self = Вы пусты!
injector-component-cannot-toggle-draw-message = Больше не набрать!
injector-component-cannot-toggle-inject-message = Нечего вводить!
injector-component-cannot-toggle-dynamic-message = Не удаётся переключить динамический режим!
injector-component-empty-message = { CAPITALIZE($injector) } { GENDER($injector) ->
    [male] пуст
    [female] пуста
    [epicene] пусты
   *[neuter] пусто
    }!
injector-component-blocked-user = Защитное снаряжение помешало вам сделать инъекцию!
injector-component-blocked-other = { CAPITALIZE($user) } не может сделать инъекцию. { CAPITALIZE($target) } под защитой брони!
injector-component-cannot-transfer-message = Вы не можете ничего переместить в { $target }!
injector-component-cannot-transfer-message-self = Вы не можете перелить жидкость в себя!
injector-component-cannot-inject-message = Вы не можете ничего ввести в { $target }!
injector-component-cannot-inject-message-self = Вы не можете сделать себе инъекцию!
injector-component-cannot-draw-message = Вы не можете ничего набрать из { $target }!
injector-component-cannot-draw-message-self = Вы не можете взять у себя пробу!
injector-component-ignore-mobs = Этот инъектор можно использовать только с ёмкостями!
injector-component-needle-injecting-user = Вы начинаете делать укол.
injector-component-needle-injecting-target = { CAPITALIZE($user) } пытается сделать вам укол!
injector-component-needle-drawing-user = Вы начинаете набирать жидкость с помощью иглы.
injector-component-needle-drawing-target = { CAPITALIZE($user) } пытается взять у вас пробу с помощью иглы!
injector-component-spray-injecting-user = Вы готовите распылитель к работе.
injector-component-spray-injecting-target = { CAPITALIZE($user) } пытается приложить к вам сопло распылителя!
injector-component-feel-prick-message = Вы чувствуете лёгкий укол!
