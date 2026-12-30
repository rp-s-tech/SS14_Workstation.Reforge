ws-roles-ghost-unknown-name = Unknown
ws-roles-ghost-unknown-description = Unknown

ws-roles-ghost-roles-desc = Opens the ghost role request window.
ws-roles-ghost-roles-client-only = You can only open the ghost roles UI on a client.

ws-roles-ghost-make-desc = Turns an entity into a ghost role.
ws-roles-ghost-make-help = Usage: { $command } <entity uid> <name> <description> [<rules>]
ws-roles-ghost-created = Made entity { $name } a ghost role.

ws-roles-ghost-invalid-args =
    Invalid amount of arguments.
    { $help }
ws-roles-ghost-invalid-uid = { $uid } is not a valid entity uid.
ws-roles-ghost-entity-not-found = No entity found with uid { $uid }
ws-roles-ghost-has-mind = Entity { $name } with id { $uid } already has a mind.
ws-roles-ghost-has-component = Entity { $name } with id { $uid } already has a { $component }

ws-roles-ghost-raffle-desc = Turns an entity into a raffled ghost role.
ws-roles-ghost-raffle-help =
    Usage: { $command } <entity uid> <name> <description> (<settings prototype> | <initial duration> <extend by> <max duration>) [<rules>]
    Durations are in seconds.
ws-roles-ghost-raffle-invalid-settings = { $settings } is not a valid raffle settings prototype. Valid options: { $options }
ws-roles-ghost-raffle-invalid-duration = The raffle initial/extends/max settings must be positive numbers.
ws-roles-ghost-raffle-initial-too-long = The initial duration must be smaller than or equal to the maximum duration.
ws-roles-ghost-raffle-created = Made entity { $name } a raffled ghost role.
