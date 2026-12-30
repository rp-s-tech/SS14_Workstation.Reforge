map-renderer-format = Неверный формат для параметра { $option }.
map-renderer-unknown = Неизвестный аргумент: { $option }
map-renderer-files = Укажите имена файлов!
map-renderer-none = Карты не выбраны.
map-renderer-integer = Номер карты должен быть целым числом. Введено: { $id }
map-renderer-not-found = Карты с номером { $id } нет в списке.
map-renderer-loading = Карты не указаны. Загружаем список…
map-renderer-list = Список карт
map-renderer-select = Введите номер карты, несколько номеров через запятую или «all» для выбора всех карт:
map-renderer-selected = Выбраны карты: { $maps }
map-renderer-by-file = Ищем карты по именам файлов…
map-renderer-lookup = Файлы не найдены на диске. Ищем в прототипах: { $maps }
map-renderer-found = Найден прототип карты: { $name }
map-renderer-missing = Для файла «{ $file }» не найден прототип карты!
map-renderer-count = Карт для отрисовки: { $count }
map-renderer-painting = Отрисовка карты «{ $map }»
map-renderer-writing = Сохраняем сетку { $width }×{ $height } в { $path }
map-renderer-failed = Не удалось отрисовать карту «{ $map }» из-за внутренней ошибки:
map-renderer-shutdown = Ошибка при завершении отрисовки: { $error }
map-renderer-processed = Обработано карт: { $count }.
map-renderer-exit = Теперь можно закрыть программу или дождаться автоматического выхода.
map-renderer-help =
    Content.MapRenderer <параметры> [имена карт]
    Параметры:
        --format <png|webp>
            Формат изображений. По умолчанию png.
        --viewer
            Создать файлы map.json для просмотрщика карт.
        -o / --output <путь>
            Каталог для сохранения карт. По умолчанию Resources/MapImages.
        -f / --files
            Использовать имена файлов вместо идентификаторов карт.
            Пример: Content.MapRenderer -f /Maps/box.yml /Maps/bagel.yml
        -m / --markers
            Показать скрытые маркеры. По умолчанию выключено.
        --parallax
            Сохранить изображения и данные параллакса для просмотрщика карт.
        -h / --help
            Вывести эту справку.
