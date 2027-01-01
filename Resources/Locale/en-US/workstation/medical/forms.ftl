ws-medical-form-record = Medical record
ws-medical-form-referral = Referral
ws-medical-form-prescription = Prescription
ws-medical-form-discharge = Discharge summary

ent-WorkstationMedicalFormRecord = medical record
    .desc = A medical department form for recording examinations and treatment.
ent-WorkstationMedicalFormReferral = medical referral
    .desc = A referral to another specialist for a consultation or procedure.
ent-WorkstationMedicalFormPrescription = prescription
    .desc = A prescription form for the station pharmacy.
ent-WorkstationMedicalFormDischarge = discharge summary
    .desc = A summary of treatment and follow-up instructions for the patient.

ws-medical-patient = Patient — { $name }
    Age — { $age }
    Species — { $species }
    Job — { $job }
ws-medical-blank-patient = Patient — ______________________
    Age — ______
    Species — ______________________
    Job — ______________________

ws-medical-blank-record = [bold]{ ws-medical-form-record }[/bold]
    { ws-medical-blank-patient }

    Examination time — ______
    Symptoms — ______________________
    Findings — ______________________
    Diagnosis — ______________________
    Treatment — ______________________

    Physician and signature — ______________________

ws-medical-record-empty = No entries on file.
ws-medical-record-entry = [bold]{ $time } • { $author }[/bold]
    { $text }
ws-medical-record-page = Page { $page } of { $total }

ws-medical-referral-fields = Specialist or department — ______________________
    Reason for referral — ______________________
    Urgency — ______________________

    Referring physician and signature — ______________________

ws-medical-prescription-fields = Medication — ______________________
    Quantity to dispense — ______________________
    Dose and route — ______________________
    Frequency and duration — ______________________

    Physician and signature — ______________________
    Dispensed by — ______________________

ws-medical-discharge-fields = Admission and discharge times — ______________________
    Diagnosis — ______________________
    Treatment given — ______________________
    Condition at discharge — ______________________
    Follow-up instructions — ______________________

    Attending physician and signature — ______________________

ws-medical-blank-referral = [bold]{ ws-medical-form-referral }[/bold]
    { ws-medical-blank-patient }

    { ws-medical-referral-fields }
ws-medical-blank-prescription = [bold]{ ws-medical-form-prescription }[/bold]
    { ws-medical-blank-patient }

    { ws-medical-prescription-fields }
ws-medical-blank-discharge = [bold]{ ws-medical-form-discharge }[/bold]
    { ws-medical-blank-patient }

    { ws-medical-discharge-fields }
