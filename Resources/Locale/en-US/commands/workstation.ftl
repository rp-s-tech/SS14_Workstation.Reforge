ws-cmd-access-limit = WARNING: Surpassing the limit of the log by { $count } entries!
ws-cmd-access-added =
    Successfully added access log to { $entity } with this information inside:
     Time of access: { $time }
     Accessed by: { $accessor }

ws-cmd-isafk-player = <playerName>

ws-cmd-clearalert-desc = Clears an alert for a player, defaulting to current player
ws-cmd-clearalert-help = clearalert <alertType> <name or userID, omit for current player>
ws-cmd-clearalert-no-entity = You don't have an entity.
ws-cmd-alert-no-component = user has no alerts component
ws-cmd-alert-invalid-type = unrecognized alertType { $type }
ws-cmd-showalert-desc = Shows an alert for a player, defaulting to current player
ws-cmd-showalert-help = showalert <alertType> <severity, -1 if no severity> <name or userID, omit for current player>
ws-cmd-showalert-no-entity = You cannot run this from the server or without an attached entity.
ws-cmd-alert-invalid-severity = invalid severity { $severity }

ws-cmd-addatmos-desc = Adds atmos support to a grid.
ws-cmd-addatmos-help = { $command } <GridId>
ws-cmd-atmos-parse-euid = Failed to parse euid '{ $uid }'.
ws-cmd-atmos-not-grid = Euid '{ $uid }' does not exist or is not a grid.

ws-cmd-addatmos-already = Grid already has an atmosphere.
ws-cmd-addatmos-added = Added atmosphere to grid { $uid }.

ws-cmd-addgas-desc = Adds gas at a certain position.
ws-cmd-addgas-help = addgas <X> <Y> <GridEid> <Gas> <moles>
ws-cmd-atmos-invalid-tile = Invalid coordinates or tile.

ws-cmd-deletegas-desc = Removes all gases from a grid, or just of one type if specified.
ws-cmd-deletegas-help = Usage: { $command } <GridId> <Gas> / { $command } <GridId> / { $command } <Gas> / { $command }
ws-cmd-deletegas-require-grid = A grid must be specified when the command isn't used by a player.
ws-cmd-deletegas-no-entity = You have no entity to get a grid from.
ws-cmd-deletegas-no-grid = You aren't on a grid to delete gas from.
ws-cmd-deletegas-require-id = A grid id must be specified if not using this command as a player.
ws-cmd-deletegas-no-entity-id = You have no entity from which to get a grid id.
ws-cmd-deletegas-invalid-name = { $name } is not a valid gas name.
ws-cmd-deletegas-invalid-integer = { $id } is not a valid integer for a grid id.
ws-cmd-deletegas-invalid-grid-id = { $id } is not a valid grid id.
ws-cmd-deletegas-invalid-gas = { $gas } is not a valid gas.
ws-cmd-deletegas-missing-grid = No grid exists with id { $id }
ws-cmd-deletegas-removed = Removed { $moles } moles from { $tiles } tiles.
ws-cmd-deletegas-removed-gas = Removed { $moles } moles of gas { $gas } from { $tiles } tiles.

ws-cmd-fillgas-desc = Adds gas to all tiles in a grid.
ws-cmd-fillgas-help = fillgas <GridEid> <Gas> <moles>
ws-cmd-atmos-invalid-grid-id = Invalid grid ID.

ws-cmd-listgases-desc = Prints a list of gases and their indices.
ws-cmd-listgases-entry = { $name } ID: { $id }

ws-cmd-removegas-desc = Removes an amount of gases.
ws-cmd-removegas-help =
    removegas <X> <Y> <GridId> <amount> <ratio>
    If <ratio> is true, amount will be treated as the ratio of gas to be removed.

ws-cmd-setatmostemp-desc = Sets a grid's temperature (in kelvin).
ws-cmd-setatmostemp-help = Usage: setatmostemp <GridId> <Temperature>
ws-cmd-atmos-invalid-temp = Invalid temperature.

ws-cmd-setatmostemp-changed = Changed the temperature of { $tiles } tiles.

ws-cmd-settemp-desc = Sets a tile's temperature (in kelvin).
ws-cmd-settemp-help = Usage: settemp <X> <Y> <GridId> <Temperature>
ws-cmd-atmos-invalid-grid = Invalid grid.

ws-cmd-showatmos-desc = Toggles seeing atmos debug overlay.
ws-cmd-showatmos-help = Usage: { $command }
ws-cmd-showatmos-enabled = Enabled the atmospherics debug overlay.
ws-cmd-showatmos-disabled = Disabled the atmospherics debug overlay.

ws-cmd-fixgridatmos-desc = Makes every tile on a grid have a roundstart gas mix.
ws-cmd-fixgridatmos-help = fixgridatmos <grid Ids>
ws-cmd-fixgridatmos-arguments = Not enough arguments.
ws-cmd-fixgridatmos-no-component = Grid "{ $uid }" has no atmosphere component, try addatmos.
ws-cmd-fixgridatmos-map = { $grid } - Map { $map }

ws-cmd-addhand-desc = Adds a hand to your entity.
ws-cmd-addhand-help = Usage: { $command } <entityUid>
ws-cmd-addhand-player-only = Only a player can run this command without arguments.
ws-cmd-addhand-no-entity = You don't have an entity to add a hand to.
ws-cmd-addhand-missing-entity = No entity found with uid { $uid }
ws-cmd-addhand-require-entity = You must specify an entity to add a hand to when using this command from the server terminal.
ws-cmd-addhand-added = Added hand to entity { $entity }

ws-cmd-appraisegrid-desc = Calculates the total value of the given grids.
ws-cmd-appraisegrid-help = appraisegrid <grid IDs>
ws-cmd-appraisegrid-missing-args = Not enough arguments.
ws-cmd-appraisegrid-invalid-grid = Invalid grid ID "{ $grid }".
ws-cmd-appraisegrid-not-found = Grid "{ $grid }" does not exist.
ws-cmd-appraisegrid-value = Grid { $grid } appraised to { $value } spesos.
ws-cmd-appraisegrid-top-items = The most valuable items were:
ws-cmd-appraisegrid-item = - { $item } @ { $price } spesos

ws-cmd-looc-desc = Send local out-of-character chat messages.
ws-cmd-looc-help = { $command } <text>

ws-cmd-user-not-found = Unable to find user with that name or ID.
ws-cmd-user-no-entity = User has no attached entity.

ws-cmd-fixrotations-desc = Sets the rotation of all occluders, low walls and windows to south.
ws-cmd-tilewalls-desc = Puts an underplating tile below every wall on a grid.
ws-cmd-grid-help = Usage: { $command } <gridId> | { $command }
ws-cmd-tilereplace-desc = Replaces one tile with another.
ws-cmd-tilereplace-help = Usage: { $command } [<gridId>] <src> <dst>
ws-cmd-grid-player-only = Only a player can run this command without a grid ID.
ws-cmd-grid-invalid-entity = { $id } is not a valid entity.
ws-cmd-grid-not-found = No grid exists with ID { $grid }.
ws-cmd-grid-missing = You are not on a grid.
ws-cmd-grid-no-entity = Grid { $grid } doesn't have an associated grid entity.
ws-cmd-fixrotations-result = Changed { $count } entities. If things seem wrong, reconnect.
ws-cmd-tiles-result = Changed { $count } tiles.

ws-cmd-godmode-desc = Makes your entity or another invulnerable to almost anything. May have irreversible effects.
ws-cmd-godmode-help = Usage: { $command } / { $command } <entityUid>
ws-cmd-godmode-no-player = An entity needs to be specified when the command isn't used by a player.
ws-cmd-godmode-no-entity = An entity needs to be specified when you aren't attached to an entity.
ws-cmd-godmode-invalid-id = { $id } isn't a valid entity ID.
ws-cmd-godmode-not-found = No entity found with ID { $id }.
ws-cmd-godmode-enabled = Enabled godmode for entity { $name } with ID { $id }.
ws-cmd-godmode-disabled = Disabled godmode for entity { $name } with ID { $id }.

ws-cmd-adddecal-desc = Creates a decal on the map.
ws-cmd-adddecal-help = { $command } <id> <x position> <y position> <gridId> [angle=<angle> zIndex=<zIndex> color=<color>]
ws-cmd-adddecal-args =
    Expected 4 to 7 arguments, got { $count }.
    Usage: { $help }
ws-cmd-adddecal-prototype = Cannot find decal prototype '{ $id }'.
ws-cmd-adddecal-x = Failed parsing x-coordinate '{ $value }'.
ws-cmd-adddecal-y = Failed parsing y-coordinate '{ $value }'.
ws-cmd-decal-grid-id = Failed parsing gridId '{ $grid }'.
ws-cmd-adddecal-space = Cannot create a decal on a space tile at { $coordinates }.
ws-cmd-adddecal-parameter = Failed parsing parameter '{ $value }'.
ws-cmd-adddecal-angle = Failed parsing angle '{ $value }'.
ws-cmd-adddecal-zindex = Failed parsing zIndex '{ $value }'.
ws-cmd-adddecal-color = Failed parsing color '{ $value }'.
ws-cmd-adddecal-unknown-key = Unknown parameter key '{ $key }'.
ws-cmd-adddecal-success = Successfully created decal { $index }.
ws-cmd-adddecal-failure = Failed to add decal.

ws-cmd-editdecal-desc = Edits a decal.
ws-cmd-editdecal-help =
    { $command } <gridId> <chunkX> <chunkY> <uid> <mode>
    Available modes:
    - position <x position> <y position>
    - color <color>
    - id <id>
    - rotation <degrees>
    - zindex <zIndex>
    - clean <cleanable>
ws-cmd-editdecal-min-args = Expected at least 6 arguments.
ws-cmd-decal-invalid-index = Failed parsing decal index.
ws-cmd-editdecal-args = Expected { $count } arguments.
ws-cmd-editdecal-parse-position = Failed parsing position.
ws-cmd-editdecal-set-position = Failed to change decal position.
ws-cmd-editdecal-parse-color = Failed parsing color.
ws-cmd-editdecal-set-color = Failed to change decal color.
ws-cmd-editdecal-set-id = Failed to change decal ID.
ws-cmd-editdecal-parse-rotation = Failed parsing degrees.
ws-cmd-editdecal-set-rotation = Failed to change decal rotation.
ws-cmd-editdecal-parse-zindex = Failed parsing zIndex.
ws-cmd-editdecal-set-zindex = Failed to change decal zIndex.
ws-cmd-editdecal-parse-cleanable = Failed parsing cleanable.
ws-cmd-editdecal-set-cleanable = Failed to change the cleanable flag for the decal.
ws-cmd-editdecal-mode = Invalid mode.

ws-cmd-rmdecal-desc = Removes a decal.
ws-cmd-rmdecal-help = { $command } <chunkX> <chunkY> <uid> <gridId>
ws-cmd-rmdecal-args =
    Expected four arguments.
    Usage: { $help }
ws-cmd-rmdecal-grid = Failed parsing gridId.
ws-cmd-rmdecal-success = Successfully removed decal { $index }.
ws-cmd-rmdecal-failure = Failed to remove decal { $index }.

ws-cmd-addtoband-first-uid = Cannot parse first UID.
ws-cmd-addtoband-second-uid = Cannot parse second UID.
ws-cmd-addtoband-inactive = Puppet instrument is not active!
ws-cmd-toggleautosave-desc = Toggles autosaving for a map.
ws-cmd-toggleautosave-help = toggleautosave <map> [path] — specify a path to enable autosaving.
ws-cmd-planet-map-id = Map ID
ws-cmd-planet-biome = Biome
ws-cmd-resave-unsupported = Multi-map or multi-grid files like { $file } are not yet supported by the { $command } command.
ws-cmd-resave-failed = Failed to resave { $file }.
ws-cmd-resave-done = Resaved all maps.
ws-cmd-mindinfo-header =
    player: { $player }, mob: { $mob }
    roles:
ws-cmd-addnpc-desc = Adds an HTN NPC component with the specified root task.
ws-cmd-addnpc-help =
    Usage: { $command } <entityId> <rootTask>
        entityId: UID of the entity that will receive the HTNComponent. You can find it in the VV menu.
        rootTask: Name of the behavior set to assign when the component initializes.
ws-cmd-addnpc-exists = Entity already has an NPC component.
ws-cmd-addnpc-success = AI component added.
ws-cmd-npcdomain-desc = Lists the domain of a particular HTN compound task.
ws-cmd-npcdomain-help = Usage: { $command } <htncompoundtask>
ws-cmd-npcdomain-missing = Unable to find HTN compound task '{ $task }'.
ws-cmd-npcdomain-hint = compound task
ws-cmd-lsobjectives-no-mind = Target entity does not have a mind!
ws-cmd-lsobjectives-header = Objectives for player { $player }:
ws-cmd-lsobjectives-none = None.

ws-cmd-biome-hint-biome = Biome
ws-cmd-biome-hint-map = Map ID
ws-cmd-biome-hint-template = Biome template
ws-cmd-biome-hint-dummy-layer = Dummy layer ID
ws-cmd-biome-hint-offset = Seed offset
ws-cmd-biome-hint-marker = Marker

ws-cmd-arrivals-option = Option
ws-cmd-law = law { $number }: { $text }

ws-cmd-one-station-required = This command requires exactly one station. Otherwise, specify a station explicitly with the ent command or a similar command.
ws-cmd-account-missing = { $station } Account { $account } : (not an account)
ws-cmd-account = { $station } Account { $account } : { $money }
ws-cmd-job-missing = { $station } job { $job } : (not a slot)
ws-cmd-job = { $station } job { $job } : { $slots }
ws-cmd-job-unlimited = infinite

ws-cmd-addcurrency-desc = Adds currency to the specified store
ws-cmd-addcurrency-help = addcurrency <uid> <currency prototype> <amount>
ws-cmd-addcurrency-count = Expected exactly 3 arguments.
ws-cmd-addcurrency-unknown = Unknown currency { $currency }
ws-cmd-addcurrency-hint-uid = <uid>
ws-cmd-addcurrency-hint-currency = <currency prototype>

ws-cmd-showvalues-help = Usage: { $command } <cargosell / lathesell / melee / itemsize / drawrate>
