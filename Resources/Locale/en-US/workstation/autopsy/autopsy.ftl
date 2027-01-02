ws-autopsy-verb = Perform autopsy
ws-autopsy-none = none
ws-autopsy-unknown = unknown
ws-autopsy-item = Autopsy report
ws-autopsy-title = Autopsy report
ws-autopsy-report =
    { "[bold]" }{ ws-autopsy-title }[/bold]
    Deceased — { $patient }
    Species — { $species }
    Time of death since shift start — { $death }
    Time of examination since shift start — { $exam }

    { "[bold]" }Findings[/bold]
    Damage — { $damage }
    Organs and body parts present — { $present }
    { $missing }

    These findings reflect the condition of the body at examination. They do not establish the cause of death.

    Signed by — { $author }
