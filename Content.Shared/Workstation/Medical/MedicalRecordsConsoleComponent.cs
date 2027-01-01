using System.Globalization;
using System.Linq;
using Content.Shared.StationRecords;
using Robust.Shared.Serialization;

namespace Content.Shared.Workstation.Medical;

[RegisterComponent]
public sealed partial class MedicalRecordsConsoleComponent : Component
{
    public const int MaxNoteLength = 512;
    public const int MaxNotes = 32;

    // Server-side session data. Neither selections nor notes are replicated with the console.
    public readonly Dictionary<EntityUid, StationRecordKey?> Selections = new();
    public TimeSpan NextPrint;

    public static bool ValidNote(string text) =>
        !string.IsNullOrWhiteSpace(text) && text.Length <= MaxNoteLength &&
        !text.Any(c => char.GetUnicodeCategory(c) is UnicodeCategory.Control or UnicodeCategory.Format
            or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator);
}

[Serializable, NetSerializable]
public enum MedicalRecordsConsoleKey : byte
{
    Key,
}

[Serializable, NetSerializable]
public sealed record MedicalNote(string Author, string Text, TimeSpan Time);

[Serializable, NetSerializable]
public sealed class MedicalRecordsConsoleState : BoundUserInterfaceMessage
{
    public Dictionary<uint, string>? RecordListing;
    public uint? SelectedKey;
    public GeneralStationRecord? StationRecord;
    public List<MedicalNote> Notes = new();
}

[Serializable, NetSerializable]
public sealed class MedicalRecordsRefresh : BoundUserInterfaceMessage;

[Serializable, NetSerializable]
public sealed class MedicalRecordsSelect(uint key) : BoundUserInterfaceMessage
{
    public readonly uint Key = key;
}

[Serializable, NetSerializable]
public sealed class MedicalRecordsAddNote(uint key, string text, uint requestId = 0) : BoundUserInterfaceMessage
{
    public readonly uint Key = key;
    public readonly string Text = text;
    public readonly uint RequestId = requestId;
}

[Serializable, NetSerializable]
public sealed class MedicalRecordsNoteAccepted(uint requestId, bool accepted) : BoundUserInterfaceMessage
{
    public readonly uint RequestId = requestId;
    public readonly bool Accepted = accepted;
}

[Serializable, NetSerializable]
public sealed class MedicalPrintResult(bool printed, TimeSpan delay) : BoundUserInterfaceMessage
{
    public readonly bool Printed = printed;
    public readonly TimeSpan Delay = delay;
}

[Serializable, NetSerializable]
public sealed class MedicalRecordsPrint(uint? key, MedicalFormKind kind) : BoundUserInterfaceMessage
{
    public readonly uint? Key = key;
    public readonly MedicalFormKind Kind = kind;
}
