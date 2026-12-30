using Content.Client.Disposal.Unit;
using Content.Client.Power.EntitySystems;
using Content.Shared.Disposal.Components;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using System.Linq;

namespace Content.Client.Disposal.Mailing;

public sealed class MailingUnitBoundUserInterface : BoundUserInterface
{
    [ViewVariables]
    private MailingUnitWindow? _mailingUnitWindow;

    public MailingUnitBoundUserInterface(EntityUid owner, Enum uiKey) : base(owner, uiKey)
    {
    }

    private void ButtonPressed(DisposalUnitUiButton button)
    {
        SendPredictedMessage(new DisposalUnitUiButtonPressedMessage(button));
    }

    private void TargetSelected(ItemList.ItemListSelectedEventArgs args)
    {
        var item = args.ItemList[args.ItemIndex];
        if (item.Metadata is string tag)
            SendPredictedMessage(new TargetSelectedMessage(tag));
    }

    // Tags are routing addresses. Only localize the text shown to the user.
    private readonly ILocalizationManager _loc = IoCManager.Resolve<ILocalizationManager>();

    private string DisplayTag(string? tag)
    {
        if (string.IsNullOrEmpty(tag))
            return string.Empty;

        var key = tag.ToLowerInvariant().Replace(' ', '-');
        return _loc.DefaultCulture?.TwoLetterISOLanguageName == "ru" &&
               _loc.TryGetString($"ws-mail-target-{key}", out var name) ? name : tag;
    }

    protected override void Open()
    {
        base.Open();

        _mailingUnitWindow = this.CreateWindow<MailingUnitWindow>();
        _mailingUnitWindow.OpenCenteredRight();

        _mailingUnitWindow.Eject.OnPressed += _ => ButtonPressed(DisposalUnitUiButton.Eject);
        _mailingUnitWindow.Engage.OnPressed += _ => ButtonPressed(DisposalUnitUiButton.Engage);
        _mailingUnitWindow.Power.OnPressed += _ => ButtonPressed(DisposalUnitUiButton.Power);

        _mailingUnitWindow.TargetListContainer.OnItemSelected += TargetSelected;

        if (EntMan.TryGetComponent(Owner, out MailingUnitComponent? component))
        {
            Refresh((Owner, component));
        }
    }

    public override void Update()
    {
        base.Update();

        if (EntMan.TryGetComponent(Owner, out MailingUnitComponent? component))
        {
            Refresh((Owner, component));
        }
    }

    public void Refresh(Entity<MailingUnitComponent> entity)
    {
        if (_mailingUnitWindow == null)
            return;

        var name = EntMan.GetComponent<MetaDataComponent>(entity.Owner).EntityName;

        _mailingUnitWindow.Title = string.IsNullOrEmpty(entity.Comp.Tag)
            ? Loc.GetString("ui-mailing-unit-window-title", ("name", name))
            : Loc.GetString("ui-mailing-unit-window-title-tagged", ("tag", DisplayTag(entity.Comp.Tag)));
        _mailingUnitWindow.Target.Text = DisplayTag(entity.Comp.Target);

        var entries = entity.Comp.TargetList.Select(target => new ItemList.Item(_mailingUnitWindow.TargetListContainer)
        {
            Text = DisplayTag(target),
            Metadata = target,
            Selected = target == entity.Comp.Target
        }).ToList();
        _mailingUnitWindow.TargetListContainer.SetItems(entries, (a, b) =>
            string.CompareOrdinal(a.Metadata as string, b.Metadata as string));

        if (!EntMan.TryGetComponent(entity.Owner, out DisposalUnitComponent? disposals))
            return;

        var disposalSystem = EntMan.System<DisposalUnitSystem>();
        var disposalState = disposalSystem.GetState((Owner, disposals));
        var fullPressure = disposalSystem.EstimatedFullPressure((Owner, disposals));
        var pressurePerSecond = disposals.PressurePerSecond;

        _mailingUnitWindow.UnitState.Text = Loc.GetString($"disposal-unit-state-{disposalState}");
        _mailingUnitWindow.FullPressure = fullPressure;
        _mailingUnitWindow.PressurePerSecond = pressurePerSecond;
        _mailingUnitWindow.PressureBar.UpdatePressure(fullPressure, pressurePerSecond);
        _mailingUnitWindow.Power.Pressed = EntMan.System<PowerReceiverSystem>().IsPowered(Owner);
        _mailingUnitWindow.Engage.Pressed = disposals.Engaged;
    }
}
