## Вспомогательные сообщения для функций локализации движка

# THE в русском передаёт имя сущности без артикля. В обеих ветках сохраняем исходное имя.
zzzz-the =
    { PROPER($ent) ->
       *[false] { $ent }
        [true] { $ent }
    }

# SUBJECT — подлежащее в именительном падеже. Для epicene используйте сказуемое во множественном числе.
zzzz-subject-pronoun =
    { GENDER($ent) ->
        [male] он
        [female] она
        [epicene] они
       *[neuter] оно
    }

# OBJECT — прямое дополнение без предлога, например «вижу её».
zzzz-object-pronoun =
    { GENDER($ent) ->
        [male] его
        [female] её
        [epicene] их
       *[neuter] его
    }

# DAT-OBJ — дательный падеж без предлога, например «передать ей».
zzzz-dat-object =
    { GENDER($ent) ->
        [male] ему
        [female] ей
        [epicene] им
       *[neuter] ему
    }

# GENITIVE — родительный падеж после предлогов «у», «от», «для», например «у неё».
zzzz-genitive =
    { GENDER($ent) ->
        [male] него
        [female] неё
        [epicene] них
       *[neuter] него
    }

# POSS-PRONOUN — самостоятельное притяжательное местоимение, например «эта карта — её».
zzzz-possessive-pronoun =
    { GENDER($ent) ->
        [male] его
        [female] её
        [epicene] их
       *[neuter] его
    }

# POSS-ADJ — притяжательное местоимение перед существительным, например «её карта».
zzzz-possessive-adjective =
    { GENDER($ent) ->
        [male] его
        [female] её
        [epicene] их
       *[neuter] его
    }

# REFLEXIVE подчёркивает, кто совершает действие, например «она сама сняла наручники».
# В сочетаниях «на себя» и «с себя» пишите возвратное местоимение прямо в сообщении.
zzzz-reflexive-pronoun =
    { GENDER($ent) ->
        [male] сам
        [female] сама
        [epicene] сами
       *[neuter] само
    }

# CONJUGATE-BE подходит для связки с творительным падежом, например «является пилотом».
# Перед кратким прилагательным опустите связку и согласуйте само прилагательное через GENDER.
zzzz-conjugate-be =
    { GENDER($ent) ->
        [epicene] являются
       *[other] является
    }

# CONJUGATE-HAVE согласуется с числом подлежащего. Для конструкции «у неё есть» используйте GENITIVE.
zzzz-conjugate-have =
    { GENDER($ent) ->
        [epicene] имеют
       *[other] имеет
    }

# CONJUGATE-BASIC получает сначала форму множественного числа, затем единственного.
zzzz-conjugate-basic =
    { GENDER($ent) ->
        [epicene] { $first }
       *[other] { $second }
    }
