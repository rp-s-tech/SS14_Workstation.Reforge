using Content.Shared.Paper;
using Content.Shared.Security.Components;
using Robust.Shared.Map;
using Robust.Shared.Utility;

namespace Content.Server.Security;

public sealed partial class GenpopSystem
{
    [Dependency] private PaperSystem _paper = default!;

    // The request only identifies the linked prisoner ID. Never take names, terms or charges
    // from the requesting client or from the current bearer of a transferable card.
    public bool TryReprintSentence(Entity<GenpopLockerComponent> ent, EntityUid actor, EntityUid card)
    {
        if (!CanEditSentence(ent, actor, card) ||
            !_sentences.TryGetValue(card, out var sentence) ||
            Timing.CurTime < sentence.NextReprint ||
            !TryComp<GenpopIdCardComponent>(card, out var id))
            return false;

        var duration = id.SentenceDuration == TimeSpan.Zero
            ? Loc.GetString("ws-genpop-life")
            : Loc.GetString("ws-genpop-minutes", ("minutes", id.SentenceDuration.TotalMinutes));

        PrintSentence(GetEjectCoordinates(ent.Owner), sentence, duration, id.Crime, Name(actor));
        sentence.NextReprint = Timing.CurTime + TimeSpan.FromSeconds(5);
        return true;
    }

    private void PrintSentence(EntityCoordinates coordinates, Sentence sentence, string duration,
        string crime, string? requestedBy)
    {
        var key = sentence.Key;
        var content = Loc.GetString("ws-genpop-document",
            ("station", FormattedMessage.EscapeText(Name(key.OriginStation))),
            ("id", key.Id),
            ("name", FormattedMessage.EscapeText(sentence.Prisoner)),
            ("officer", FormattedMessage.EscapeText(sentence.Issuer)),
            ("duration", duration),
            ("crime", FormattedMessage.EscapeText(crime)));

        if (requestedBy != null)
            content += "\n\n" + Loc.GetString("ws-sentence-copy-issued",
                ("officer", FormattedMessage.EscapeText(requestedBy)));

        var paper = SpawnAttachedTo("WorkstationSentencePaper", coordinates);
        var title = requestedBy == null ? "ws-genpop-title" : "ws-sentence-copy-title";
        MetaDataSystem.SetEntityName(paper, Loc.GetString(title, ("id", key.Id)));
        var document = Comp<PaperComponent>(paper);
        _paper.SetContent((paper, document), content);
        _paper.TryStamp((paper, document), new StampDisplayInfo
        {
            StampedName = "ws-genpop-stamp",
            StampedColor = Color.FromHex("#bb3232"),
        }, "paper_stamp-warden");
    }
}
