delivery-recipient-examine = Получатель — { $recipient }, { $job }.
delivery-already-opened-examine = Уже вскрыто.
delivery-earnings-examine = За доставку станция получит [color=yellow]{ $spesos }[/color] { RU-PLURAL($spesos, "кредит", "кредита", "кредитов") }.
delivery-recipient-no-name = Безымянный
delivery-recipient-no-job = должность неизвестна
delivery-unlocked-self = Вы разблокировали отправление «{ $delivery }» отпечатком пальца.
delivery-opened-self = Вы открыли отправление «{ $delivery }».
delivery-unlocked-others = { CAPITALIZE($recipient) } { GENDER($possadj) ->
        [female] разблокировала
        [epicene] разблокировали
        [neuter] разблокировало
       *[other] разблокировал
    } отправление «{ $delivery }» отпечатком пальца.
delivery-opened-others = { CAPITALIZE($recipient) } { GENDER($recipient) ->
        [female] открыла
        [epicene] открыли
        [neuter] открыло
       *[other] открыл
    } отправление «{ $delivery }».
delivery-unlock-verb = Разблокировать
delivery-open-verb = Открыть
delivery-slice-verb = Вскрыть
delivery-teleporter-amount-examine =
    Внутри [color=yellow]{ $amount }[/color] { RU-PLURAL($amount, "отправление", "отправления", "отправлений") }.
delivery-teleporter-empty = { CAPITALIZE($entity) } пуст.
delivery-teleporter-empty-verb = Забрать почту
delivery-priority-examine = Это [color=orange]{ $type } с высоким приоритетом[/color]. На доставку осталось [color=orange]{ $time }[/color].
delivery-priority-delivered-examine = Это [color=orange]{ $type } с высоким приоритетом[/color]. Доставлено вовремя.
delivery-priority-expired-examine = Это [color=orange]{ $type } с высоким приоритетом[/color]. Доставка просрочена.
delivery-fragile-examine = Это [color=red]{ $type } с хрупким содержимым[/color]. Доставьте в целости и получите бонус.
delivery-fragile-broken-examine = Это [color=red]{ $type } с хрупким содержимым[/color]. Содержимое сильно повреждено. ПОТРАЧЕНО.
delivery-bomb-examine = Это [color=purple]{ $type } с бомбой[/color]. Ох нет, а впрочем...
delivery-bomb-primed-examine = Это [color=purple]{ $type } с бомбой[/color]. Зря вы тратите время на чтение.
