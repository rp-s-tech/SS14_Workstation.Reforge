cmd-roleban-desc = Запрещает игроку занимать указанную должность
cmd-roleban-help = Использование: roleban <имя или ID пользователя> <должность> <причина> [минуты, 0 или пропуск — навсегда] [тяжесть]
cmd-roleban-hint-1 = <имя или ID пользователя>
cmd-roleban-hint-2 = <ID должности или отдела>
cmd-roleban-hint-3 = <причина>
cmd-roleban-hint-4 = [минуты, 0 или пропуск — навсегда]
cmd-roleban-hint-5 = [тяжесть]
cmd-roleban-hint-duration-1 = Навсегда
cmd-roleban-hint-duration-2 = 1 день
cmd-roleban-hint-duration-3 = 3 дня
cmd-roleban-hint-duration-4 = 1 неделя
cmd-roleban-hint-duration-5 = 2 недели
cmd-roleban-hint-duration-6 = 1 месяц
cmd-roleunban-desc = Снимает запрет на роль
cmd-roleunban-help = Использование: roleunban <ID запрета на роль>
cmd-roleunban-unable-to-parse-id =
    Неверный ID запрета: { $id }. Введите целое число.
    { $help }
cmd-roleunban-hint-1 = <ID запрета на роль>
cmd-rolebanlist-desc = Выводит список запретов на роли для игрока
cmd-rolebanlist-help = Использование: rolebanlist <имя или ID пользователя> [включить снятые запреты: true/false]
cmd-rolebanlist-hint-1 = <имя или ID пользователя>
cmd-rolebanlist-hint-2 = [включить снятые запреты: true/false]
cmd-roleban-minutes-parse = { $time } — недопустимое количество минут.
    { $help }
cmd-roleban-severity-parse = Недопустимая степень тяжести нарушения: { $severity }.
    { $help }
cmd-roleban-arg-count = Недопустимое количество аргументов.
cmd-roleban-job-parse = Должность «{ $job }» не существует.
cmd-roleban-name-parse = Невозможно найти игрока с таким именем.
cmd-roleban-success = Для { $target } { $length } установлен запрет на роли: { $role }. Причина: { $reason }
cmd-roleban-inf = навсегда
cmd-roleban-until = до { $expires }
cmd-departmentban-desc = Запрещает игроку занимать любую должность в указанном отделе
cmd-departmentban-help = Использование: departmentban <имя или ID пользователя> <отдел> <причина> [минуты, 0 или пропуск — навсегда] [тяжесть]
