using System.Globalization;
using System.Text;
using Content.Shared.Humanoid.Prototypes;
using Content.Shared.Paper;
using Content.Shared.StationRecords;
using Content.Shared.Workstation.Medical;
using Robust.Shared.Utility;

namespace Content.Server.Workstation.Medical;

public sealed partial class MedicalFormSystem : EntitySystem
{
    [Dependency] private PaperSystem _paper = default!;

    /// <summary>
    /// The console supplies the authorized station record. A null record always prints
    /// the editable prototype template, even if the operator has selected a patient.
    /// </summary>
    public EntityUid? Print(EntityUid console, MedicalFormKind kind, GeneralStationRecord? patient = null,
        IReadOnlyList<MedicalNote>? notes = null)
    {
        var (prototype, title, fields) = kind switch
        {
            MedicalFormKind.Record => ("WorkstationMedicalFormRecord", "ws-medical-form-record", null),
            MedicalFormKind.Referral => ("WorkstationMedicalFormReferral", "ws-medical-form-referral", "ws-medical-referral-fields"),
            MedicalFormKind.Prescription => ("WorkstationMedicalFormPrescription", "ws-medical-form-prescription", "ws-medical-prescription-fields"),
            MedicalFormKind.Discharge => ("WorkstationMedicalFormDischarge", "ws-medical-form-discharge", "ws-medical-discharge-fields"),
            _ => (null, null, null),
        };

        if (prototype == null || title == null)
            return null;

        var position = Transform(console).Coordinates;
        var first = SpawnAttachedTo(prototype, position);
        if (patient == null)
            return first;

        var species = ProtoMan.TryIndex<SpeciesPrototype>(patient.Species, out var prototypeSpecies)
            ? Loc.GetString(prototypeSpecies.Name)
            : patient.Species;
        var details = Loc.GetString("ws-medical-patient",
            ("name", Field(patient.Name)), ("age", patient.Age),
            ("species", Field(species)), ("job", Field(patient.JobTitle)));
        var header = $"[bold]{Loc.GetString(title)}[/bold]\n{details}\n\n";
        if (fields != null)
        {
            _paper.SetContent(first, header + Loc.GetString(fields));
            return first;
        }

        // Keep every note intact and repeat the patient's details on detached sheets.
        var pages = RecordPages(notes, Comp<PaperComponent>(first).ContentSize - header.Length);
        for (var i = 0; i < pages.Count; i++)
        {
            var sheet = i == 0 ? first : SpawnAttachedTo(prototype, position);
            var paper = Comp<PaperComponent>(sheet);
            paper.EditingDisabled = true;
            var number = Loc.GetString("ws-medical-record-page", ("page", i + 1), ("total", pages.Count));
            _paper.SetContent((sheet, paper), $"{header}{pages[i]}\n\n{number}");
        }

        return first;
    }

    private List<string> RecordPages(IReadOnlyList<MedicalNote>? notes, int available)
    {
        if (notes == null || notes.Count == 0)
            return [Loc.GetString("ws-medical-record-empty")];

        const int footerReserve = 64;
        var pages = new List<string>();
        var page = new StringBuilder();
        foreach (var note in notes)
        {
            var entry = Loc.GetString("ws-medical-record-entry",
                ("time", note.Time.ToString(@"hh\:mm\:ss", CultureInfo.InvariantCulture)),
                ("author", Field(note.Author)), ("text", Field(note.Text)));

            if (page.Length > 0 && page.Length + entry.Length + 2 + footerReserve > available)
            {
                pages.Add(page.ToString());
                page.Clear();
            }
            if (page.Length > 0)
                page.Append("\n\n");
            page.Append(entry);
        }

        pages.Add(page.ToString());
        return pages;
    }

    private static string Field(string value)
    {
        var text = new StringBuilder(value.Length);
        foreach (var c in value)
        {
            text.Append(char.GetUnicodeCategory(c) is UnicodeCategory.Control or UnicodeCategory.Format
                or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator ? ' ' : c);
        }
        return FormattedMessage.EscapeText(text.ToString());
    }
}
