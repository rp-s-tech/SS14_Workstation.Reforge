discord-watchlist-connection-header =На сервер «{ $serverName }» { RU-PLURAL($players, "подключился", "подключились", "подключились") } { $players } { RU-PLURAL($players, "игрок", "игрока", "игроков") } из списка наблюдения
discord-watchlist-connection-entry = - { $playerName } — «{ $message }»{ $expiry ->
        [0] { "" }
       *[other] { " " }(срок истекает <t:{ $expiry }:R>)
    }{ $otherWatchlists ->
        [0] { "" }
       *[other] { " " }и ещё { $otherWatchlists } { RU-PLURAL($otherWatchlists, "пометка", "пометки", "пометок") }
    }
