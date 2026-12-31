using Content.Shared.Hands;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Inventory.Events;
using Content.Shared.Storage.Components;
using Robust.Client.GameObjects;
using Robust.Shared.Containers;

namespace Content.Client.Storage.Systems;

/// <summary>
/// Shows when a bag's magnet is equipped. Capacity and pickup remain controlled by MagnetPickupSystem.
/// </summary>
public sealed partial class MagnetPickupVisualsSystem : EntitySystem
{
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SpriteSystem _sprites = default!;

    [SubscribeLocalEvent]
    private void OnEquipped(EntityUid uid, MagnetPickupComponent component, GotEquippedEvent args)
    {
        if (!component.RequireActiveHand && component.SlotFlags is { } slots)
            SetActive(uid, (args.SlotFlags & slots) != 0);
    }

    [SubscribeLocalEvent]
    private void OnInserted(EntityUid uid, MagnetPickupComponent component, EntGotInsertedIntoContainerMessage args)
    {
        // A replicated insertion into an already selected hand need not trigger HandSelectedEvent.
        if (component.RequireActiveHand && component.SlotFlags == null)
            SetActive(uid, _hands.TryGetActiveItem(args.Container.Owner, out var held) && held == uid);
    }

    [SubscribeLocalEvent]
    private void OnSelected(EntityUid uid, MagnetPickupComponent component, HandSelectedEvent args)
    {
        if (component.RequireActiveHand && component.SlotFlags == null)
            SetActive(uid, true);
    }

    [SubscribeLocalEvent]
    private void OnDeselected(EntityUid uid, MagnetPickupComponent component, HandDeselectedEvent args)
    {
        if (component.RequireActiveHand)
            SetActive(uid, false);
    }

    [SubscribeLocalEvent]
    private void OnRemoved(EntityUid uid, MagnetPickupComponent component, EntGotRemovedFromContainerMessage args)
    {
        SetActive(uid, false);
    }

    [SubscribeLocalEvent]
    private void OnShutdown(Entity<MagnetPickupComponent> ent, ref ComponentShutdown args)
    {
        if (!TerminatingOrDeleted(ent.Owner))
            SetActive(ent.Owner, false);
    }

    private void SetActive(EntityUid uid, bool active)
    {
        if (!TryComp<SpriteComponent>(uid, out var sprite)
            || sprite.BaseRSI?.TryGetState("orebag_on", out _) != true
            || !_sprites.TryGetLayer(uid, 0, out var layer, false)
            || layer.State.Name is not ("icon" or "orebag_on"))
            return;

        var state = active ? "orebag_on" : "icon";
        if (layer.State.Name != state)
            _sprites.LayerSetRsiState((uid, sprite), 0, state);
    }
}
