map-renderer-format = Invalid format specified for option: { $option }
map-renderer-unknown = Unknown argument: { $option }
map-renderer-files = No file names specified!
map-renderer-none = No maps were chosen
map-renderer-integer = The chosen id is not a valid integer: { $id }
map-renderer-not-found = No map found with chosen id: { $id }
map-renderer-loading = Didn't specify any maps to paint! Loading the map list...
map-renderer-list = Map List
map-renderer-select = Select one, multiple separated by commas or "all":
map-renderer-selected = Selected maps: { $maps }
map-renderer-by-file = Retrieving maps by file names...
map-renderer-lookup = Following map files did not exist on disk directly, searching through prototypes: { $maps }
map-renderer-found = Found matching map prototype: { $name }
map-renderer-missing = Found no map prototype for file '{ $file }'!
map-renderer-count = Creating images for { $count } maps
map-renderer-painting = Painting map { $map }
map-renderer-writing = Writing grid of size { $width }x{ $height } to { $path }
map-renderer-failed = Painting map { $map } failed due to an internal exception:
map-renderer-shutdown = Exception while shutting down painter: { $error }
map-renderer-processed = Processed { $count } maps.
map-renderer-exit = It's now safe to manually exit the process (automatic exit in a few moments...)
map-renderer-help =
    Content.MapRenderer <options> [map names]
    Options:
        --format <png|webp>
            Specifies the format the map images will be exported as.
            Defaults to: png
        --viewer
            Causes the map renderer to create the map.json files required for use with the map viewer.
        -o / --output <output path>
            Changes the path the rendered maps will get saved to.
            Defaults to Resources/MapImages
        -f / --files
            This option tells the map renderer that you supplied a list of map file names instead of their ids.
            Example: Content.MapRenderer -f /Maps/box.yml /Maps/bagel.yml
        -m / --markers
            Show hidden markers on map render. Defaults to false.
        --parallax
            Output images and data used for map viewer parallax.
        -h / --help
            Displays this help text
