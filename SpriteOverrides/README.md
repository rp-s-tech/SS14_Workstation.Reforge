# SpriteOverrides

В Reforge исходные файлы в `Resources/Textures` совпадают с базой разработки. Изменения хранятся здесь. Сборка не читает соседние репозитории. На клиент уходит только результирующий ресурс по штатному пути.

## Запуск

Выполняйте команды из корня проекта с инициализированным RobustToolbox и .NET 10. Для обычной разработки используйте `dotnet build Content.Client -c DebugOpt` и `dotnet build Content.Server -c DebugOpt`. Запускайте собранные приложения в стандартной структуре каталогов. После изменения манифеста или рисунка пересоберите обе стороны и перезапустите их. Запуск с `--no-build` использует предыдущий результат.

- Для обычной сборки без RID [MSBuild](../MSBuild/SpriteOverrides.targets) подготавливает раздельные `Content.{Client,Server}/obj/SpriteMount`. В `Modules/Assemblies` находятся ссылки или копии сборок, в `Layer/Textures` — только замены. Сначала читается слой, затем оригинал. Для переноса dev-сборки на другую машину сохраните и эти каталоги, и `bin`, `Resources`, `RobustToolbox/Resources`. Для тестовых пар и YAML-линтера слой подключает [TestPair](../Content.IntegrationTests/Pair/TestPair.cs).
- Для Release с `FullRelease=true` результат формирует [ClientPackaging.WriteResources](../Content.Packaging/ClientPackaging.cs). Этот путь общий для ZIP и Magic ACZ. Hybrid ACZ вкладывает клиентский архив. Отдельный каталог SpriteOverrides на сервере из готового архива не нужен. При запуске Magic из исходников нужны каталог замен и обе собранные стороны.
- Проверяемое полное дерево можно получить командой `dotnet run --project Content.Packaging -c DebugOpt -- sprites stage obj/SpritePreview`. Путь назначения должен быть новым и находиться вне `Resources` и `SpriteOverrides`. Результат — `Resources/` и `sprite-report.json`. Отчёт содержит имена, контрольные суммы файлов, группы, потребителей и признак расхождения с базовыми метаданными. Не накладывайте замену второй раз поверх этой копии.

## Правка рисунка

1. Выберите группу в [groups](groups/) или создайте `groups/<id>.json` по [примеру инструментов](groups/tools.json). Нужны версия 1, совпадающий с именем файла `id`, массив зависимостей `dependsOn` и массив `sprites`. Цикл или отсутствующая зависимость блокирует сборку.
2. Укажите точный путь от `Resources/Textures` со слешами, источник с ревизией и путём, лицензию, исходный текст авторства и реальные ID потребителей. Проверьте происхождение каждого состояния. В частности, связанные форки могут содержать разные лицензии одного рисунка.
3. Для RSI укажите `baseMetaSha256` по исходному JSON с переводами строк LF. В `expectedHeader` скопируйте поля верхнего уровня, кроме `states`, `copyright` и `license`. Сборщик сохраняет порядок и состояние не затронутых записей. Изменение общего заголовка или лицензии требует решения. Исходная атрибуция сохраняется, для выбранных состояний добавляются авторство и источник.
4. Для замены состояния добавьте в `states` его имя, точное исходное описание `baseState` и SHA-256 исходного PNG в `baseSha256`. Запишите новый PNG в `files/<путь.rsi>/<имя>.png`, хеш в `sha256`. SHA-256 PNG всегда считается по сырым байтам. Независимые состояния одного RSI могут принадлежать разным группам.
5. Если меняется описание, передайте полную новую запись `state` с тем же именем. Для одной правки задержек пропустите `sha256` и новый файл. Для добавления задайте `add: true`, `name`, `state`, `sha256` и новый файл без базовых полей. Дополнительное состояние само не подключает механику. Проверьте имена, вычисляемые кодом, например вид, руку, префикс и слой. Автоматического удаления и переименования нет.
6. Для отдельного PNG укажите путь к самому файлу, `baseSha256` и `sha256` на уровне записи без массива состояний. Размер должен сохраниться. Перед поставкой отдельно подтвердите, что имеющийся `attributions.yml` покрывает замену. Обновление авторства в YAML этим форматом не поддерживается. Не включайте такой PNG, если записи недостаточно.

При обновлении апстрима сравните отчёт со старой базой. Независимые изменения в соседних состояниях сохраняются. Несовпадение затронутой записи или контрольной суммы останавливает сборку. Не подгоняйте хеши без проверки. Для отката исключите группу и зависимые записи из активных JSON, пересоберите dev и пакеты. Файлы без активных записей не попадают в упаковку.

## Проверки

Пример PowerShell для свежего каталога. Для полного сравнения PNG нужны Pillow и PyPNG. Валидатор RSI использует jsonschema.

```powershell
dotnet build Content.Packaging -c DebugOpt
$p = 'Content.Packaging/bin/DebugOpt/net10.0/Content.Packaging.dll'
$stage = Join-Path ([IO.Path]::GetTempPath()) ([guid]::NewGuid().ToString())
dotnet $p sprites stage $stage
python -B Tools/test_sprite_overrides.py $p
python -B Tools/test_sprite_pilot.py --resources "$stage/Resources"
python -B RobustToolbox/Schemas/validate_rsis.py "$stage/Resources/"
$env:SS14_SPRITE_PILOT = '1'
dotnet test Content.IntegrationTests -c DebugOpt --filter "FullyQualifiedName~SpriteOverridePilotTest" -- NUnit.ConsoleOut=0 NUnit.MapWarningTo=Failed
dotnet run --project Content.YAMLLinter -c DebugOpt
```

[CI](../.github/workflows/sprite-overrides.yml) показывает сравнение с контрольной сборкой из тех же DLL без папки замен. Для упаковки используйте изолированную копию проекта. Обычная команда упаковки очищает `bin` и `release`. [Проверка ZIP](../Tools/check_sprite_package.py) сравнивает путь, хеш, метаданные и с `--all-pixels` каждый кадр. Для проверки выдачи на тестовом сервере используйте `--cvar status.enabled=true --cvar status.bind=localhost:18271 --cvar acz.blob_compress=false` и `python -B Tools/check_sprite_acz.py --client release/SS14.Client.zip`. Для Magic в каталоге сервера не должно быть готового `Content.Client.zip`. Для Hybrid проверьте его наличие. Проверка загрузки шести атласов использует несжатые блоки протокола.
