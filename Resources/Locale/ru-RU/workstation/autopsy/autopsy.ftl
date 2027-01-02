ws-autopsy-verb = Провести вскрытие
ws-autopsy-none = нет
ws-autopsy-unknown = нет данных
ws-autopsy-item = Акт вскрытия
ws-autopsy-title = Патологоанатомическое заключение
ws-autopsy-report =
    { "[bold]" }{ ws-autopsy-title }[/bold]
    Умерший — { $patient }
    Вид — { $species }
    Время смерти от начала смены — { $death }
    Время вскрытия от начала смены — { $exam }

    { "[bold]" }Результаты осмотра[/bold]
    Повреждения — { $damage }
    Обнаружены органы и части тела — { $present }
    { $missing }

    Данные отражают состояние тела на момент вскрытия. По ним нельзя однозначно установить причину смерти.

    Подпись врача — { $author }
