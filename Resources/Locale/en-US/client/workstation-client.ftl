# Administrative notes
ws-client-notes-player-error = <Error>
ws-client-notes-admin-error = [{ generic-error }]
ws-client-notes-unknown-round = Unknown round
ws-client-notes-rounds =
    { $count ->
        [1] Round { $rounds }
       *[other] Rounds { $rounds }
    }
ws-client-notes-playtime = { $hours }h
ws-client-notes-expiry = { $days }d { $time }
ws-client-notes-missing-roles = what:You should not be seeing this
ws-client-notes-ban-for = for
ws-client-notes-type =
    { $type ->
        [Note] { admin-note-editor-type-note }
        [Watchlist] { admin-note-editor-type-watchlist }
        [Message] { admin-note-editor-type-message }
        [ServerBan] { admin-note-editor-type-server-ban }
        [RoleBan] { admin-note-editor-type-role-ban }
       *[other] { $type }
    }
ws-client-notes-severity =
    { $severity ->
        [None] { admin-note-editor-severity-none }
        [Minor] Minor
        [Medium] Medium
        [High] High
       *[other] { $severity }
    }

# Impact filter
ws-client-logs-impact =
    { $impact ->
        [Low] Low
        [Medium] Medium
        [High] High
        [Extreme] Extreme
       *[other] { $impact }
    }

# Short for Inherit and Deleted
ws-client-permissions-inherit-short = I
ws-client-entity-deleted-short = D

# Access reader overlay
ws-client-access-disabled = -Disabled
ws-client-access-set = +Set
ws-client-access-unrestricted = +Unrestricted
ws-client-access-key = +Key
ws-client-access-tag = -Tag

# Atmospheric debug overlay
ws-client-atmos-no-air = No Air
ws-client-atmos-no-group = None
ws-client-atmos-moles = Moles: { $moles }
ws-client-atmos-temperature = Temp: { $temperature }
ws-client-atmos-excited = Excited: { $group }
ws-client-atmos-space = Space: { $state }
ws-client-atmos-map = Map: { $state }
ws-client-atmos-no-grid = NoGrid: { $state }
ws-client-atmos-immutable = Immutable: { $state }

# Patron tiers
ws-client-credits-nuclear-operative = Nuclear Operative
ws-client-credits-syndicate-agent = Syndicate Agent
ws-client-credits-revolutionary = Revolutionary

# Credits, see Resources/Credits/*.txt
ws-client-credits-ss13 =
    For creating and maintaining this awesome game: Goonstation, /tg/station, Baystation12, CEV-Eris, /vg/station, and countless others.
    Many art assets taken from various SS13 codebases under the CC-BY-SA-3.0 license. Goonstation assets licensed under CC-BY-SA-NC-3.0.
ws-client-credits-original-remake =
    For creating and releasing the original remake, which this project is based on:
    Edad, Hamshot (Ben Guilbert), Keelin, Nannek (a wanker), Nyxation (Tyler Merta), Ostaf, Supernorn (Adam Riches), Synchronic (Joseph Riches), Tan Teck Weng, Volundr
ws-client-credits-in-memoriam =
    { "" }[color=white][bold]ArcLumin[/bold][/color] - March 8th, 2017
    { "" }[color=white][bold]OrdoDictionary[/bold][/color] - August 26th, 2020
    { "" }[color=white][bold]DrSingh[/bold][/color] - September 5th, 2022
    { "" }[color=white][bold]Desolane900[/bold][/color] - Circa 2023, unknown date
    { "" }[color=white][bold]PWNRA[/bold][/color], A. A. 'Gramps' Silverton - Circa 2025, unknown date
    { "" }[color=white][bold]Honkertron[/bold][/color] - Unknown date
    { "" }[color=white][bold]Quanteey[/bold][/color] - Circa 2025, unknown date
ws-client-credits-special-thanks =
    Exadv1 for creating Space Station 13.
    All the uncountable people providing feedback and support throughout the community.
    { "" }[color=white]You[/color], without whom there'd be no point to all this.

# Palette Advanced
ws-client-palette-advanced = Advanced
ws-client-palette-advanced-commandlight = commandlight
ws-client-palette-advanced-commandmedium = commandmedium
ws-client-palette-advanced-commanddark = commanddark
ws-client-palette-advanced-commandblack = commandblack
ws-client-palette-advanced-securitylight = securitylight
ws-client-palette-advanced-securitymedium = securitymedium
ws-client-palette-advanced-securitydark = securitydark
ws-client-palette-advanced-securityblack = securityblack
ws-client-palette-advanced-medicallight = medicallight
ws-client-palette-advanced-medicalmedium = medicalmedium
ws-client-palette-advanced-medicaldark = medicaldark
ws-client-palette-advanced-medicalblack = medicalblack
ws-client-palette-advanced-engineeringlight = engineeringlight
ws-client-palette-advanced-engineeringmedium = engineeringmedium
ws-client-palette-advanced-engineeringdark = engineeringdark
ws-client-palette-advanced-engineeringblack = engineeringblack
ws-client-palette-advanced-sciencelight = sciencelight
ws-client-palette-advanced-sciencemedium = sciencemedium
ws-client-palette-advanced-sciencedark = sciencedark
ws-client-palette-advanced-scienceblack = scienceblack
ws-client-palette-advanced-cargolight = cargolight
ws-client-palette-advanced-cargomedium = cargomedium
ws-client-palette-advanced-cargodark = cargodark
ws-client-palette-advanced-cargoblack = cargoblack
ws-client-palette-advanced-salvagelight = salvagelight
ws-client-palette-advanced-salvagemedium = salvagemedium
ws-client-palette-advanced-salvagedark = salvagedark
ws-client-palette-advanced-salvageblack = salvageblack
ws-client-palette-advanced-servicelight = servicelight
ws-client-palette-advanced-servicemedium = servicemedium
ws-client-palette-advanced-servicedark = servicedark
ws-client-palette-advanced-serviceblack = serviceblack
ws-client-palette-advanced-neutrallight = neutrallight
ws-client-palette-advanced-neutralmedium = neutralmedium
ws-client-palette-advanced-neutraldark = neutraldark
ws-client-palette-advanced-neutralblack = neutralblack

# Palette KoboldColors
ws-client-palette-koboldcolors = KoboldColors
ws-client-palette-koboldcolors-foresta = ForestA
ws-client-palette-koboldcolors-forestb = ForestB
ws-client-palette-koboldcolors-forestc = ForestC
ws-client-palette-koboldcolors-forestd = ForestD
ws-client-palette-koboldcolors-foreste = ForestE
ws-client-palette-koboldcolors-forestf = ForestF
ws-client-palette-koboldcolors-deserta = DesertA
ws-client-palette-koboldcolors-desertb = DesertB
ws-client-palette-koboldcolors-desertc = DesertC
ws-client-palette-koboldcolors-desertd = DesertD
ws-client-palette-koboldcolors-deserte = DesertE
ws-client-palette-koboldcolors-desertf = DesertF
ws-client-palette-koboldcolors-swampa = SwampA
ws-client-palette-koboldcolors-swampb = SwampB
ws-client-palette-koboldcolors-swampc = SwampC
ws-client-palette-koboldcolors-swampd = SwampD
ws-client-palette-koboldcolors-swampe = SwampE
ws-client-palette-koboldcolors-swampf = SwampF
ws-client-palette-koboldcolors-cavea = CaveA
ws-client-palette-koboldcolors-caveb = CaveB
ws-client-palette-koboldcolors-cavec = CaveC
ws-client-palette-koboldcolors-caved = CaveD
ws-client-palette-koboldcolors-cavee = CaveE
ws-client-palette-koboldcolors-cavef = CaveF
ws-client-palette-koboldcolors-technired = TechniRed
ws-client-palette-koboldcolors-techniorange = TechniOrange
ws-client-palette-koboldcolors-technigreen = TechniGreen
ws-client-palette-koboldcolors-techniblue = TechniBlue
ws-client-palette-koboldcolors-technicyan = TechniCyan
ws-client-palette-koboldcolors-technipurple = TechniPurple
ws-client-palette-koboldcolors-technifuchsia = TechniFuchsia

# Palette KoboldHornColors
ws-client-palette-koboldhorncolors = KoboldHornColors
ws-client-palette-koboldhorncolors-horna = HornA
ws-client-palette-koboldhorncolors-hornb = hornB
ws-client-palette-koboldhorncolors-hornc = hornC

# Palette ScurretColors
ws-client-palette-scurretcolors = ScurretColors
ws-client-palette-scurretcolors-normal = Normal
ws-client-palette-scurretcolors-innocent = Innocent
ws-client-palette-scurretcolors-angry = Angry
ws-client-palette-scurretcolors-perceptive = Perceptive
ws-client-palette-scurretcolors-eldritch = Eldritch
ws-client-palette-scurretcolors-fat = Fat
ws-client-palette-scurretcolors-violent = Violent
ws-client-palette-scurretcolors-speedy = Speedy
ws-client-palette-scurretcolors-mutated = Mutated
ws-client-palette-scurretcolors-damned = Damned

# Palette Departmental
ws-client-palette-departmental = Departmental
ws-client-palette-departmental-command = command
ws-client-palette-departmental-medical = medical
ws-client-palette-departmental-service = service
ws-client-palette-departmental-engineering = engineering
ws-client-palette-departmental-security = security
ws-client-palette-departmental-bar = bar
ws-client-palette-departmental-science = science
ws-client-palette-departmental-cargo = cargo
ws-client-palette-departmental-janitor = janitor
ws-client-palette-departmental-chemistry = chemistry
ws-client-palette-departmental-virology = virology
ws-client-palette-departmental-atmospherics = atmospherics
ws-client-palette-departmental-salvage = salvage
ws-client-palette-departmental-neutral = neutral
ws-client-palette-departmental-neutrallight = neutralLight

# Palette Emagged
ws-client-palette-emagged = Emagged
ws-client-palette-emagged-red = red
ws-client-palette-emagged-orange = orange
ws-client-palette-emagged-yellow = yellow
ws-client-palette-emagged-lime = lime
ws-client-palette-emagged-bright-blue = bright_blue
ws-client-palette-emagged-cyan = cyan
ws-client-palette-emagged-purple = purple

# Palette Rainbow
ws-client-palette-rainbow = Rainbow
ws-client-palette-rainbow-blue = blue
ws-client-palette-rainbow-red = red
ws-client-palette-rainbow-pink = pink
ws-client-palette-rainbow-brown = brown
ws-client-palette-rainbow-green = green
ws-client-palette-rainbow-cyan = cyan
ws-client-palette-rainbow-yellow = yellow

# Palette Sixteen
ws-client-palette-sixteen = Sixteen
ws-client-palette-sixteen-black = black
ws-client-palette-sixteen-red = red
ws-client-palette-sixteen-green = green
ws-client-palette-sixteen-brown = brown
ws-client-palette-sixteen-blue = blue
ws-client-palette-sixteen-purple = purple
ws-client-palette-sixteen-cyan = cyan
ws-client-palette-sixteen-light-gray = light gray
ws-client-palette-sixteen-gray = gray
ws-client-palette-sixteen-pink = pink
ws-client-palette-sixteen-lime = lime
ws-client-palette-sixteen-yellow = yellow
ws-client-palette-sixteen-light-blue = light blue
ws-client-palette-sixteen-magenta = magenta
ws-client-palette-sixteen-orange = orange
ws-client-palette-sixteen-white = white

# Palette Material
ws-client-palette-material = Material
ws-client-palette-material-red = red
ws-client-palette-material-red-darken-2 = red-darken-2
ws-client-palette-material-red-accent-2 = red-accent-2
ws-client-palette-material-purple = purple
ws-client-palette-material-purple-accent-2 = purple-accent-2
ws-client-palette-material-purple-accent-4 = purple-accent-4
ws-client-palette-material-blue = blue
ws-client-palette-material-blue-lighten-2 = blue-lighten-2
ws-client-palette-material-blue-darken-2 = blue-darken-2
ws-client-palette-material-cyan = cyan
ws-client-palette-material-cyan-lighten-2 = cyan-lighten-2
ws-client-palette-material-cyan-darken-2 = cyan-darken-2
ws-client-palette-material-cyan-accent-2 = cyan-accent-2
ws-client-palette-material-cyan-accent-4 = cyan-accent-4
ws-client-palette-material-teal = teal
ws-client-palette-material-teal-lighten-2 = teal-lighten-2
ws-client-palette-material-teal-accent-2 = teal-accent-2
ws-client-palette-material-teal-accent-4 = teal-accent-4
ws-client-palette-material-green = green
ws-client-palette-material-green-darken-2 = green-darken-2
ws-client-palette-material-green-accent-2 = green-accent-2
ws-client-palette-material-green-accent-4 = green-accent-4
ws-client-palette-material-lime = lime
ws-client-palette-material-lime-darken-2 = lime-darken-2
ws-client-palette-material-lime-accent-2 = lime-accent-2
ws-client-palette-material-lime-accent-4 = lime-accent-4
ws-client-palette-material-amber = amber
ws-client-palette-material-amber-lighten-2 = amber-lighten-2
ws-client-palette-material-amber-darken-2 = amber-darken-2
ws-client-palette-material-amber-accent-2 = amber-accent-2
ws-client-palette-material-amber-accent-4 = amber-accent-4

# Palette ChatNames
ws-client-palette-chatnames = Chat Names
ws-client-palette-chatnames-ploink = ploink
ws-client-palette-chatnames-ourple = ourple
ws-client-palette-chatnames-us-navy = us-navy
ws-client-palette-chatnames-yet-another-blue = yet-another-blue
ws-client-palette-chatnames-cyan = cyan
ws-client-palette-chatnames-fake-color = fake-color
ws-client-palette-chatnames-green = green
ws-client-palette-chatnames-you-wish-you-were-green = you-wish-you-were-green
ws-client-palette-chatnames-piss = piss
ws-client-palette-chatnames-orange = orange
ws-client-palette-chatnames-the-orange-she-tells-you-not-to-worry-about = the-orange-she-tells-you-not-to-worry-about
ws-client-palette-chatnames-red = red
