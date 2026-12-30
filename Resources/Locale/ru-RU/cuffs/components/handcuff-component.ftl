handcuff-component-target-self = Вы начинаете заковывать себя.
handcuff-component-cuffs-broken-error = Наручники сломаны!
handcuff-component-target-has-no-hands-error = { $targetName } не имеет рук!
handcuff-component-target-has-no-free-hands-error = { $targetName } не имеет свободных рук!
handcuff-component-too-far-away-error = Вы слишком далеко, чтобы использовать наручники!
handcuff-component-start-cuffing-observer = { $user } начинает заковывать { $target }!
handcuff-component-start-cuffing-self-observer = { $user } { CONJUGATE-BASIC($target, "пытаются", "пытается") } надеть на себя наручники.
handcuff-component-start-cuffing-target-message = Вы начинаете заковывать { $targetName }.
handcuff-component-start-cuffing-by-other-message = { $otherName } начинает заковывать вас!
handcuff-component-cuff-observer-success-message = { $user } надевает наручники на { $target }.
handcuff-component-cuff-self-observer-success-message = { $user } { GENDER($target) ->
        [female] сама надела
        [epicene] сами надели
        [neuter] само надело
       *[other] сам надел
    } на себя наручники.
handcuff-component-cuff-other-success-message = Вы успешно заковали { $otherName }.
handcuff-component-cuff-by-other-success-message = { $otherName } надевает на вас наручники!
handcuff-component-cuff-self-success-message = Вы заковали себя.
handcuff-component-cuff-interrupt-message = Вам помешали заковать { $targetName }!
handcuff-component-cuff-interrupt-other-message = { $otherName } { GENDER($otherEnt) ->
        [female] попыталась
        [epicene] попытались
        [neuter] попыталось
       *[other] попытался
    } надеть на вас наручники, но вы помешали!
handcuff-component-cuff-interrupt-self-message = Вам помешали заковать себя.
handcuff-component-cuff-interrupt-buckled-message = Вы не можете пристегнуться в наручниках!
handcuff-component-cuff-interrupt-unbuckled-message = Вы не можете отстегнуться в наручниках!
handcuff-component-cannot-drop-cuffs = Вы не можете надеть наручники на { $target }.
