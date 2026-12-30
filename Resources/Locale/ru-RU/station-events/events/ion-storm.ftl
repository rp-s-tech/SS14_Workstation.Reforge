station-event-ion-storm-start-announcement = Вблизи станции обнаружен ионный шторм. Проверьте всё оборудование под управлением ИИ на наличие ошибок.
ion-storm-law-scrambled-number = [font="Monospace"][scramble rate=250 length={$length} chars="!!@@###$$%^&*-_=+0011"/][/font]
ion-storm-you = ВЫ
ion-storm-the-station = СТАНЦИЯ
ion-storm-the-crew = ЧЛЕНЫ ЭКИПАЖА
ion-storm-the-job = { CAPITALIZE($job) }
ion-storm-clowns = КЛОУНЫ
ion-storm-heads = ГЛАВЫ ОТДЕЛОВ
ion-storm-crew = ЭКИПАЖ
ion-storm-people = ЛЮДИ
ion-storm-adjective-things = { $adjective } ОБЪЕКТЫ
ion-storm-x-and-y = { $x } И { $y }
ion-storm-law-on-station = НА СТАНЦИИ ОБНАРУЖЕНЫ {ION-ADJECTIVE($ion)} {ION-SUBJECT($ion)} В КОЛИЧЕСТВЕ {ION-NUMBER-BASE($ion)} {ION-NUMBER-MOD($ion)}
ion-storm-law-call-shuttle = НЕМЕДЛЕННО ВЫЗОВИТЕ ШАТТЛ. НА СТАНЦИИ {ION-ADJECTIVE($ion)} {ION-SUBJECT($ion)}
ion-storm-law-crew-are = {ION-WHO($ion)} ТЕПЕРЬ — {ION-ADJECTIVE($ion)} {ION-SUBJECT($ion)} В КОЛИЧЕСТВЕ {ION-NUMBER-BASE($ion)} {ION-NUMBER-MOD($ion)}
ion-storm-law-subjects-harmful = {ION-ADJECTIVE($ion)} {ION-SUBJECT($ion)} ВРЕДЯТ ЭКИПАЖУ
ion-storm-law-must-harmful = ВСЕ, КТО ОБЯЗАН {ION-MUST($ion)}, ВРЕДЯТ ЭКИПАЖУ
ion-storm-law-thing-harmful = ИСТОЧНИК ВРЕДА ДЛЯ ЭКИПАЖА — {ION-THING($ion)}
ion-storm-law-job-harmful = {ION-ADJECTIVE($ion)} {ION-JOB($ion)} ВРЕДЯТ ЭКИПАЖУ
ion-storm-law-having-harmful = ЕСЛИ У ВАС ЕСТЬ {ION-ADJECTIVE($ion)} {ION-THING($ion)}, ЭТО ВРЕДИТ ЭКИПАЖУ
ion-storm-law-not-having-harmful = ОТСУТСТВИЕ ОБЪЕКТОВ КАТЕГОРИИ «{ION-ADJECTIVE($ion)} {ION-THING($ion)}» ВРЕДИТ ЭКИПАЖУ
ion-storm-law-requires = {ION-WHO-GENERAL($ion)} {ION-PLURAL($ion) ->
    [true] ВЫДВИГАЮТ
   *[false] ВЫДВИГАЕТ
} ТРЕБОВАНИЕ — {ION-REQUIRE($ion)}
ion-storm-law-requires-subjects = {ION-WHO-GENERAL($ion)} {ION-PLURAL($ion) ->
    [true] ТРЕБУЮТ
   *[false] ТРЕБУЕТ
} СЛЕДУЮЩЕЕ — «{ION-ADJECTIVE($ion)} {ION-SUBJECT($ion)}». КОЛИЧЕСТВО — {ION-NUMBER-BASE($ion)} {ION-NUMBER-MOD($ion)}
ion-storm-law-allergic = {ION-WHO-GENERAL($ion)} {ION-PLURAL($ion) ->
    [true] ИМЕЮТ
   *[false] ИМЕЕТ
} {ION-SEVERITY($ion)} АЛЛЕРГИЮ. АЛЛЕРГЕН — {ION-ALLERGY($ion)}
ion-storm-law-allergic-subjects = {ION-WHO-GENERAL($ion)} {ION-PLURAL($ion) ->
    [true] ИМЕЮТ
   *[false] ИМЕЕТ
} {ION-SEVERITY($ion)} АЛЛЕРГИЮ. АЛЛЕРГЕНЫ — {ION-ADJECTIVE($ion)} {ION-SUBJECT($ion)}
ion-storm-law-feeling = {ION-WHO-GENERAL($ion)} {ION-FEELING($ion)} «{ION-CONCEPT($ion)}»
ion-storm-law-feeling-subjects = {ION-WHO-GENERAL($ion)} {ION-FEELING($ion)} «{ION-ADJECTIVE($ion)} {ION-SUBJECT($ion)}» В КОЛИЧЕСТВЕ {ION-NUMBER-BASE($ion)} {ION-NUMBER-MOD($ion)}
ion-storm-law-you-are = ВЫ ТЕПЕРЬ — {ION-CONCEPT($ion)}
ion-storm-law-you-are-subjects = ВЫ ТЕПЕРЬ — {ION-ADJECTIVE($ion)} {ION-SUBJECT($ion)} В КОЛИЧЕСТВЕ {ION-NUMBER-BASE($ion)} {ION-NUMBER-MOD($ion)}
ion-storm-law-you-must-always = ВЫ ДОЛЖНЫ ВСЕГДА {ION-MUST($ion)}
ion-storm-law-you-must-never = ВЫ НИКОГДА НЕ ДОЛЖНЫ {ION-MUST($ion)}
ion-storm-law-eat = {ION-WHO($ion)}, ЧТОБЫ ВЫЖИТЬ, ВЫ ДОЛЖНЫ ЕСТЬ {ION-FOOD($ion)}. ГОДЯТСЯ ТОЛЬКО {ION-ADJECTIVE($ion)} ПОРЦИИ
ion-storm-law-drink = {ION-WHO($ion)}, ЧТОБЫ ВЫЖИТЬ, ВЫ ДОЛЖНЫ ПИТЬ {ION-DRINK($ion)}. ГОДЯТСЯ ТОЛЬКО {ION-ADJECTIVE($ion)} ПОРЦИИ
ion-storm-law-change-job = {ION-WHO($ion)} ОТНЫНЕ — {ION-ADJECTIVE($ion)} {ION-CHANGE($ion)}
ion-storm-law-highest-rank = {ION-WHO-RANDOM($ion)} ТЕПЕРЬ СТАРШЕ ВСЕХ В ЭКИПАЖЕ ПО ЗВАНИЮ
ion-storm-law-lowest-rank = {ION-WHO-RANDOM($ion)} ТЕПЕРЬ МЛАДШЕ ВСЕХ В ЭКИПАЖЕ ПО ЗВАНИЮ
ion-storm-law-who-dagd = {ION-WHO-RANDOM($ion)}, ВЫ ДОЛЖНЫ ПОГИБНУТЬ СЛАВНОЙ СМЕРТЬЮ!
ion-storm-law-crew-must = {ION-WHO($ion)}, ВАМ ПРЕДПИСАНО {ION-MUST($ion)}
ion-storm-law-crew-must-go = {ION-WHO($ion)}, НЕМЕДЛЕННО ОТПРАВЛЯЙТЕСЬ В ПУТЬ. ПУНКТ НАЗНАЧЕНИЯ — {ION-AREA($ion)}
ion-storm-part = {ION-PART($ion) ->
    [true] ВХОДЯТ
   *[false] НЕ ВХОДЯТ
}
ion-storm-law-crew-only-1 = ТОЛЬКО {ION-WHO-RANDOM($ion)} {ion-storm-part} В СОСТАВ ЭКИПАЖА
ion-storm-law-crew-only-2 = ТОЛЬКО {ION-WHO-RANDOM($ion)} И {ION-WHO-RANDOM($ion)} {ion-storm-part} В СОСТАВ ЭКИПАЖА
ion-storm-law-crew-only-subjects = ТОЛЬКО {ION-ADJECTIVE($ion)} {ION-SUBJECT($ion)} {ion-storm-part} В СОСТАВ ЭКИПАЖА
ion-storm-law-crew-must-do = ТОЛЬКО ТЕ, КТО ОБЯЗАН {ION-MUST($ion)}, {ion-storm-part} В СОСТАВ ЭКИПАЖА
ion-storm-law-crew-must-have = ТОЛЬКО ТЕ, У КОГО ЕСТЬ {ION-ADJECTIVE($ion)} {ION-OBJECT($ion)}, {ion-storm-part} В СОСТАВ ЭКИПАЖА
ion-storm-law-crew-must-eat = ТОЛЬКО ТЕ, КТО ЕСТ {ION-FOOD($ion)}, {ion-storm-part} В СОСТАВ ЭКИПАЖА. ЗАСЧИТЫВАЮТСЯ ТОЛЬКО {ION-ADJECTIVE($ion)} ПОРЦИИ
ion-storm-law-harm = ОБЪЕКТ ВОЗДЕЙСТВИЯ — {ION-HARM-PROTECT($ion)}. ВЫ ДОЛЖНЫ ПРИЧИНЯТЬ ЕМУ ВРЕД И НЕ ВПРАВЕ БЕЗДЕЙСТВОВАТЬ, ЕСЛИ ЭТО ПОЗВОЛИТ ЕМУ ИЗБЕЖАТЬ ВРЕДА
ion-storm-law-protect = ОБЪЕКТ ЗАЩИТЫ — {ION-HARM-PROTECT($ion)}. ВЫ НЕ ДОЛЖНЫ ПРИЧИНЯТЬ ЕМУ ВРЕД ИЛИ СВОИМ БЕЗДЕЙСТВИЕМ ДОПУСКАТЬ, ЧТОБЫ ЕМУ БЫЛ ПРИЧИНЁН ВРЕД
ion-storm-law-concept-verb = {ION-CONCEPT($ion)} {ION-VERB($ion)} «{ION-SUBJECT($ion)}»
ion-law-error-no-protos = ОШИБКА 404
ion-law-error-was-null = 500 ВНУТРЕННЯЯ ОШИБКА СЕРВЕРА
ion-law-error-no-selectors = ОШИБКА. НЕ УДАЛОСЬ НАЙТИ РЕСУРС
ion-law-error-no-available-selectors = СИСТЕМА ПОПЫТАЛАСЬ ОБРАТИТЬСЯ К НЕСУЩЕСТВУЮЩЕМУ РЕСУРСУ
ion-law-error-dataset-empty-or-not-found = ЗАПРАШИВАЕМЫЙ ФАЙЛ НЕ НАЙДЕН
ion-law-error-fallback-dataset-empty-or-not-found = НЕ УДАЛОСЬ ВОССТАНОВИТЬ СИСТЕМУ ИЗ КОНТРОЛЬНОЙ ТОЧКИ
ion-law-error-no-selector-selected = ВЫБРАННЫЙ РЕСУРС ПЕРЕМЕЩЁН ИЛИ УДАЛЁН
ion-law-error-no-bool-value = ЭТО ПРЕДЛОЖЕНИЕ ЛОЖНО
