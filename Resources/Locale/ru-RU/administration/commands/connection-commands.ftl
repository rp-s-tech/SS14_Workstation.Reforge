cmd-grant_connect_bypass-desc = Временно разрешает пользователю подключаться без обычных проверок.
cmd-grant_connect_bypass-help =
    Использование: grant_connect_bypass <пользователь> [срок в минутах]
    Временно снимает для пользователя обычные ограничения на подключение.
    Исключение действует только на этом сервере, по умолчанию в течение часа.
    Пользователь сможет войти независимо от белого списка, режима «Паник-бункер» и лимита игроков.
cmd-grant_connect_bypass-arg-user = <пользователь>
cmd-grant_connect_bypass-arg-duration = [срок в минутах]
cmd-grant_connect_bypass-invalid-args = Ожидается 1 или 2 аргумента.
cmd-grant_connect_bypass-unknown-user = Не удалось найти пользователя «{ $user }».
cmd-grant_connect_bypass-invalid-duration = Недопустимый срок действия «{ $duration }».
cmd-grant_connect_bypass-success = Для пользователя «{ $user }» добавлено временное исключение.
