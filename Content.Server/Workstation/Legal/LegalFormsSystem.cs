using System.Globalization;
using System.Linq;
using Content.Shared.GameTicking;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Inventory;
using Content.Shared.Paper;
using Content.Shared.Storage;
using Content.Shared.Storage.EntitySystems;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Server.Workstation.Legal;

/// <summary>Ordinary editable stationery. The agent's name is not a credential or a command signature.</summary>
public sealed partial class LegalFormsSystem : EntitySystem
{
    [Dependency] private InventorySystem _inventory = default!;
    [Dependency] private SharedStorageSystem _storage = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private PaperSystem _paper = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<PlayerSpawnCompleteEvent>(args => IssueForms(args.Mob, args.JobId));
    }

    internal void IssueForms(EntityUid mob, string? jobId)
    {
        if (jobId != "IAA" || TerminatingOrDeleted(mob))
            return;

        var name = string.Concat(Name(mob).Select(c => char.GetUnicodeCategory(c) is
            UnicodeCategory.Control or UnicodeCategory.Format or UnicodeCategory.LineSeparator
            or UnicodeCategory.ParagraphSeparator ? ' ' : c));
        var footer = Loc.GetString("ws-legal-agent", ("name", FormattedMessage.EscapeText(name)));
        _inventory.TryGetSlotEntity(mob, "back", out var backpack);

        Give("WorkstationLegalSentenceReview");
        Give("WorkstationLegalCentComRequest");

        void Give(EntProtoId prototype)
        {
            var sheet = SpawnAttachedTo(prototype, Transform(mob).Coordinates);
            var paper = Comp<PaperComponent>(sheet);
            _paper.SetContent((sheet, paper), $"{paper.Content}\n\n{footer}");
            if (backpack is { } bag && TryComp<StorageComponent>(bag, out var storage) &&
                _storage.Insert(bag, sheet, out _, storageComp: storage, playSound: false))
                return;

            _hands.PickupOrDrop(mob, sheet, animate: false, dropNear: true);
        }
    }
}
