ws-cmd-adminremarks-help = Usage: { $command }

ws-cmd-owoify-desc = For when you need everything to be cat. Uses OwOAccent's formatting on the name and description of an entity.
ws-cmd-owoify-help = { $command } <id>

ws-cmd-pardon-not-found = No ban found with ID { $id }.

ws-cmd-remove-uid-help = Usage: { $command } <uid>
ws-cmd-rmbodypart-desc = Detaches the specified body part from the body it belongs to, if any.
ws-cmd-rmstorage-desc = Removes the specified entity from storage, if stored.
ws-cmd-rmmechanism-desc = Removes the specified organ from the body part that contains it, if any.
ws-cmd-rmbodypart-success = Removed body part { $entity }
ws-cmd-rmstorage-failed = Could not remove from storage.
ws-cmd-rmmechanism-success = Removed organ { $entity }

ws-cmd-rolebanlist-args = Invalid number of arguments. { $help }
ws-cmd-rolebanlist-boolean = Argument two ({ $value }) is not a boolean.
ws-cmd-rolebanlist-player = Unable to find a player with that name or ID.
ws-cmd-rolebanlist-empty = No role bans found for that user.
ws-cmd-rolebanlist-record = ID: { $id }: Role(s): { $roles } Reason: { $reason }

ws-cmd-setoutfit-no-inventory = Target entity does not have an inventory!

ws-cmd-solution-arguments =
    Not enough arguments.
    { $help }
ws-cmd-solution-empty = Entity does not have any solutions!
ws-cmd-solution-missing =
    Entity does not have a "{ $solution }" solution. Valid solutions are:
    { $validSolutions }

ws-cmd-setsolutioncapacity-desc = Set the capacity (maximum volume) of a solution.
ws-cmd-setsolutioncapacity-help = Usage: { $command } <target> <solution> <new capacity>
ws-cmd-setsolutioncapacity-parse = Failed to parse new capacity.
ws-cmd-setsolutioncapacity-negative = Cannot set the maximum volume of a solution to a negative number.

ws-cmd-setsolutiontemperature-desc = Set the temperature of a solution.
ws-cmd-setsolutiontemperature-help = Usage: { $command } <target> <solution> <new temperature>
ws-cmd-setsolutiontemperature-parse = Failed to parse new temperature.
ws-cmd-setsolutiontemperature-nonpositive = Cannot set the temperature of a solution to a non-positive number.

ws-cmd-setsolutionthermalenergy-desc = Set the thermal energy of a solution.
ws-cmd-setsolutionthermalenergy-help = Usage: { $command } <target> <solution> <new thermal energy>
ws-cmd-setsolutionthermalenergy-parse = Failed to parse new thermal energy.
ws-cmd-setsolutionthermalenergy-zero-capacity = A solution with zero heat capacity must have zero thermal energy.
ws-cmd-setsolutionthermalenergy-nonpositive = A solution with positive heat capacity must have positive thermal energy.

ws-cmd-showghosts-desc = Shows (true) or hides (false) ghosts and revenants currently in the game.
ws-cmd-showghosts-help = { $command } <visible>

ws-cmd-variantize-parse = Failed to parse euid '{ $euid }'.
ws-cmd-variantize-not-grid = Euid '{ $euid }' does not exist or is not a grid.

ws-cmd-warp-desc = Teleports you to predefined areas on the map.
ws-cmd-warp-help =
    { $command } <location>
    Use the name or ID of a warp point on the map. Specify '?' to list the available names and IDs.
ws-cmd-warp-not-in-game = You are not in-game!
ws-cmd-warp-location = That location does not exist!
ws-cmd-warp-hint = <warp point | ?>

ws-cmd-addstorage-desc = Inserts an entity into the specified storage.
ws-cmd-addstorage-help = Usage: { $command } <entity UID> <storage UID>
ws-cmd-addstorage-not-storage = Cannot insert the entity. The target is not a storage container.

ws-cmd-addreagent-desc = Adds a reagent to a solution or removes it if the quantity is negative.
ws-cmd-addreagent-help = Usage: { $command } <target> <solution> <reagent> <quantity>
ws-cmd-addreagent-missing-args =
    Not enough arguments.
    { $help }
ws-cmd-addreagent-no-solutions = This entity has no solutions.
ws-cmd-addreagent-invalid-solution =
    This entity has no solution named "{ $solution }". Available solutions:
    { $solutions }
ws-cmd-addreagent-unknown-reagent = Unknown reagent prototype.
ws-cmd-addreagent-invalid-quantity = Could not parse the reagent quantity.

ws-cmd-adminlogbulk-desc = Adds debug log entries to the database.
ws-cmd-adminlogbulk-help = Usage: { $command } <amount> [parallel: true/false]
ws-cmd-adminlogbulk-added = Log entries added: { $count }. Elapsed time: { $elapsed } ms.

ws-cmd-clearbluespacelockerlinks-desc = Removes outgoing bluespace links from the specified storage. Incoming links remain intact.
ws-cmd-clearbluespacelockerlinks-help = Usage: { $command } <storage UID>
ws-cmd-linkbluespacelocker-desc = Creates a bluespace link from one storage container to another.
ws-cmd-linkbluespacelocker-help = Usage: { $command } <two-way link: true/false> <origin storage UID> <target storage UID>

ws-cmd-loadgamemap-invalid-prototype = The prototype specified for map { $mapId } is invalid.
ws-cmd-loadgamemap-loaded = Grids loaded: { $count }.
