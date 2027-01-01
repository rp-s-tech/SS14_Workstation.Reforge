ws-medical-form-record = Медицинская карта
ws-medical-form-referral = Направление
ws-medical-form-prescription = Рецепт
ws-medical-form-discharge = Выписной эпикриз

ent-WorkstationMedicalFormRecord = медицинская карта
    .desc = Бланк медицинского отдела для записей об осмотрах и лечении.
ent-WorkstationMedicalFormReferral = медицинское направление
    .desc = Направление к специалисту на консультацию или процедуру.
ent-WorkstationMedicalFormPrescription = рецепт
    .desc = Рецептурный бланк для аптеки станции.
ent-WorkstationMedicalFormDischarge = выписной эпикриз
    .desc = Сведения о лечении и рекомендации пациенту после выписки.

ws-medical-patient = Пациент — { $name }
    Возраст — { $age }
    Вид — { $species }
    Должность — { $job }
ws-medical-blank-patient = Пациент — ______________________
    Возраст — ______
    Вид — ______________________
    Должность — ______________________

ws-medical-blank-record = [bold]{ ws-medical-form-record }[/bold]
    { ws-medical-blank-patient }

    Время осмотра — ______
    Жалобы — ______________________
    Результаты осмотра — ______________________
    Диагноз — ______________________
    Лечение — ______________________

    Врач и подпись — ______________________

ws-medical-record-empty = В карте пока нет записей.
ws-medical-record-entry = [bold]{ $time } • { $author }[/bold]
    { $text }
ws-medical-record-page = Лист { $page } из { $total }

ws-medical-referral-fields = Специалист или отделение — ______________________
    Цель направления — ______________________
    Срочность — ______________________

    Направивший врач и подпись — ______________________

ws-medical-prescription-fields = Препарат — ______________________
    Количество к выдаче — ______________________
    Доза и способ применения — ______________________
    Частота и длительность приёма — ______________________

    Врач и подпись — ______________________
    Отпустил — ______________________

ws-medical-discharge-fields = Время поступления и выписки — ______________________
    Диагноз — ______________________
    Проведённое лечение — ______________________
    Состояние при выписке — ______________________
    Рекомендации — ______________________

    Лечащий врач и подпись — ______________________

ws-medical-blank-referral = [bold]{ ws-medical-form-referral }[/bold]
    { ws-medical-blank-patient }

    { ws-medical-referral-fields }
ws-medical-blank-prescription = [bold]{ ws-medical-form-prescription }[/bold]
    { ws-medical-blank-patient }

    { ws-medical-prescription-fields }
ws-medical-blank-discharge = [bold]{ ws-medical-form-discharge }[/bold]
    { ws-medical-blank-patient }

    { ws-medical-discharge-fields }
