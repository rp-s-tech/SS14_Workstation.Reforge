uploadfolder-command-description = Загружает на сервер папку и всё её содержимое из каталога UserData/UploadFolder.
uploadfolder-command-help = uploadfolder <папка внутри UserData/UploadFolder>
uploadfolder-command-wrong-args = Укажите одну папку для загрузки.
uploadfolder-command-folder-not-found = Папка «{ $folder }» не найдена.
uploadfolder-command-resource-upload-disabled = Загрузка ресурсов по сети отключена. Проверьте переменные конфигурации сервера.
uploadfolder-command-file-too-big = Загрузка отменена. Размер файла «{ $filename }» превышает лимит в { $sizeLimit } МБ.

uploadfolder-command-success =
    { $fileCount ->
        [one] Загружен { $fileCount } файл.
        [few] Загружено { $fileCount } файла.
       *[other] Загружено { $fileCount } файлов.
    }
