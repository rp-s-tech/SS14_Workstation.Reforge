ent-ERTSpawnerLeader = ERT leader deployment point
ent-ERTSpawnerEngineering = ERT engineer deployment point
ent-ERTSpawnerJanitor = ERT janitor deployment point
ent-ERTSpawnerMedical = ERT medic deployment point
ent-ERTSpawnerSrcurity = ERT security officer deployment point
ent-ERTSpawnerCBURN = CBURN agent deployment point
ent-WorkstationArtifactIntake = artifact receiving terminal
    .desc = Place closed artifact containers with attached reports within two tiles and activate the terminal.

cmd-wsresponse-desc = Approves a pending request and opens ERT or CBURN roles at Central Command. Requests expire after ten minutes.
cmd-wsresponse-help = { $command } <ert|cburn> [station ID]
cmd-wsartifacttransfer-desc = Docks an approved transport carrying researched artifacts at Central Command.
cmd-wsartifacttransfer-help = { $command } <shuttle ID> [station ID]
ws-response-request = Central Command operator { $actor } requests responders for { $station }. Reason — { $reason }. Approve within 10 minutes with wsresponse ert { $id } or wsresponse cburn { $id }.
ws-response-no-team = No pending request or available deployment points for that team at Central Command.
ws-response-dispatched = Request approved. Roles opened — { $count }.
ws-response-transfer-failed = Check the mission stage, artifacts and reports. Undock the transport and power its pilot console. Central Command needs a free port.
ws-response-transferred = Artifact transport docked at Central Command.

ws-artifact-order = Crew of { $station }, clear a docking port. A shipment of artifacts for research is due in five minutes.
ws-artifact-page-research =
    Central Command • Research program
    Station { $station } • Sheet 1 of 2

    Clear a standard docking port for the courier within five minutes. After docking, you have ten minutes to unload all artifacts from the cargo pallets, move them to the lab and leave the ship.

    Science must unlock at least one node on each delivered artifact. Substitutions are prohibited. Write a separate report for each artifact. Record its name on the first line, activation conditions and observed effect on the second, and the responsible researcher's full name and position on the third.

    Seal each specimen in a separate artifact container and attach its report to the outside as a paper label.
ws-artifact-page-return =
    Central Command • Return shipment
    Station { $station } • Sheet 2 of 2

    Engineering must build a transport shuttle with a docking airlock, pilot cabin, power and breathable atmosphere. Provide a separate compartment of at least 2 × 2 tiles for each container.

    After unloading the courier and finishing research, load all containers onto the transport. Fax Central Command to request inspection of the shuttle and reports. Undock before the scheduled transfer and await flight clearance.

    At Central Command, unload the containers in the arrivals hall. Place them within two tiles of the receiving terminal and activate it. Submit the final report once the full shipment is acknowledged.

ws-artifact-unavailable = Artifact delivery suspended. Ask Central Command to reissue the order after checking the base and ports.
ws-artifact-busy = The courier could not dock. Free a standard port. Retrying in one minute.
ws-artifact-unload = Central Command courier docked. Artifacts aboard — { $count }. Unload within ten minutes.
ws-artifact-five = Five minutes until the courier departs.
ws-artifact-thirty = Courier departing in thirty seconds. Leave the ship.
ws-artifact-research = The courier has departed. Complete research and prepare the transport for inspection.
ws-artifact-held = Automatic departure canceled. Check the courier, finish research and prepare the transport for inspection.
ws-artifact-courier-lost = Contact with the courier lost. Continue researching surviving specimens and preparing the transport.
ws-artifact-lost = Specimens or receiving facility unavailable. Program halted. Contact Central Command for instructions.
ws-artifact-rejected = No new specimens. Unload the sealed crate with a studied specimen and a three-line report onto the base.
ws-artifact-accepted = Specimens accepted — { $count }.
ws-artifact-remaining = Central Command acknowledges receipt. Specimens outstanding — { $count }.
ws-artifact-finished = Central Command confirms receipt of all researched artifacts. Awaiting the final station report.
