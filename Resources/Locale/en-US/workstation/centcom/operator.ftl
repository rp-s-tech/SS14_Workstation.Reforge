id-card-access-level-workstation-centcom-operator = Central Command operator console
job-name-workstation-centcom-operator = Central Command Operator
job-description-workstation-centcom-operator = Handle station reports, reply to faxes and relay Central Command orders.

cmd-wsccoperator-desc = Assigns a lobby observer to the Central Command operator desk.
cmd-wsccoperator-help = wsccoperator <username> [stationNetId]
cmd-wsccoperator-player = Observer username
cmd-wsccoperator-station = Station network ID
cmd-wsccoperator-invalid-station = No active Central Command destination for that station.
cmd-wsccoperator-ambiguous = Multiple stations are active. Specify the station network ID.
cmd-wsccoperator-observer = The player must join as an observer from the lobby.
cmd-wsccoperator-restricted = This player is not eligible for the operator role.
cmd-wsccoperator-no-spawn = No suitable operator desk is available at Central Command.
cmd-wsccoperator-no-id = Could not equip the operator ID card. The player remains an observer.
cmd-wsccoperator-success = Assigned { $player } as a Central Command operator.

ent-WorkstationCentComOperatorIDCard = Central Command operator ID card
    .desc = Grants access to the Central Command operator console.
ent-WorkstationCentComOperatorPDA = Central Command operator PDA
    .desc = A green PDA for handling station correspondence.
ent-SpawnPointWorkstationCentComOperator = Central Command operator spawn point
