using Content.Shared.Chat;
using Content.Shared.Speech.Components;

namespace Content.Shared.Speech.EntitySystems;

public sealed partial class VoiceOverrideSystem : EntitySystem
{
    [SubscribeLocalEvent]
    private void OnTransformSpeakerName(Entity<VoiceOverrideComponent> ent, ref TransformSpeakerNameEvent args)
    {
        if (!ent.Comp.Enabled)
            return;

        if (ent.Comp.NameOverride is { } name)
            args.VoiceName = name;
        else if (ent.Comp.NameOverrideId is { } id)
            args.VoiceName = Loc.GetString(id);

        args.SpeechVerb = ent.Comp.SpeechVerbOverride ?? args.SpeechVerb;
    }
}
