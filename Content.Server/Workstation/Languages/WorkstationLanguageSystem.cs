using Content.Server.Popups;
using Content.Shared.Ghost.Components;
using Content.Shared.Humanoid;
using Content.Shared.Mind.Components;
using Content.Shared.Verbs;
using Robust.Shared.Configuration;

namespace Content.Server.Workstation.Languages;

[CVarDefs]
public static class WorkstationLanguageCVars
{
    public static readonly CVarDef<bool> Enabled =
        CVarDef.Create("workstation.languages_enabled", false, CVar.SERVERONLY);
}

/// <summary>
/// Common is implicit. Only an explicit native-language selection is stored on the server.
/// </summary>
public sealed partial class WorkstationLanguageSystem : EntitySystem
{
    [Dependency] private IConfigurationManager _config = default!;
    [Dependency] private PopupSystem _popup = default!;

    private readonly Dictionary<EntityUid, string> _selected = new();
    private bool _enabled;

    public override void Initialize()
    {
        base.Initialize();

        Subs.CVar(_config, WorkstationLanguageCVars.Enabled, enabled =>
        {
            _enabled = enabled;
            if (!enabled)
                _selected.Clear();
        }, true);

        SubscribeLocalEvent<HumanoidProfileComponent, GetVerbsEvent<Verb>>(OnGetVerbs);
        SubscribeLocalEvent<HumanoidProfileComponent, MindRemovedMessage>((ent, ref _) => _selected.Remove(ent.Owner));
        SubscribeLocalEvent<HumanoidProfileComponent, ComponentShutdown>((ent, ref _) => _selected.Remove(ent.Owner));
    }

    private string? NativeLanguage(EntityUid uid)
    {
        if (!TryComp<HumanoidProfileComponent>(uid, out var profile) || HasComp<GhostComponent>(uid))
            return null;

        var species = profile.Species.Id;
        return GetSounds(species) == null ? null : species;
    }

    public string? GetLanguage(EntityUid speaker)
    {
        if (!_enabled || !_selected.TryGetValue(speaker, out var language))
            return null;

        // A profile may have changed in place since the player chose a language.
        if (NativeLanguage(speaker) == language)
            return language;

        _selected.Remove(speaker);
        return null;
    }

    public bool TrySetLanguage(EntityUid speaker, string? language)
    {
        if (!_enabled || NativeLanguage(speaker) is not { } native)
            return false;

        if (language == null)
            _selected.Remove(speaker);
        else if (language == native)
            _selected[speaker] = language;
        else
            return false;

        return true;
    }

    public bool Understands(EntityUid listener, string language)
    {
        return !_enabled || HasComp<GhostComponent>(listener) || NativeLanguage(listener) == language;
    }

    private void OnGetVerbs(Entity<HumanoidProfileComponent> ent, ref GetVerbsEvent<Verb> args)
    {
        var user = args.User;
        if (!_enabled || user != ent.Owner || !args.CanInteract || NativeLanguage(user) is not { } native)
            return;

        var next = GetLanguage(user) == null ? native : null;
        var slug = next?.ToLowerInvariant() ?? "common";
        var name = Loc.GetString($"workstation-language-{slug}-name");
        args.Verbs.Add(new Verb
        {
            Text = Loc.GetString("workstation-language-switch", ("language", name)),
            Act = () =>
            {
                if (TrySetLanguage(user, next))
                    _popup.PopupEntity(Loc.GetString("workstation-language-selected", ("language", name)), user, user);
            },
        });
    }

    private static string? GetSounds(string language)
    {
        return language switch
        {
            "Reptilian" => "ssithasszesh",
            "Moth" => "fufurimifa",
            "Diona" => "ruumoraala",
            "Arachnid" => "tkikriktek",
            "SlimePerson" => "blubulop",
            "Dwarf" => "kharadum",
            "Vox" => "kraskrik",
            "Vulpkanin" => "rauwarru",
            _ => null,
        };
    }

    /// <summary>
    /// Keep word lengths and speech punctuation. The replacement sounds depend only on
    /// position and language, so repeated deliveries agree without encoding the original words.
    /// </summary>
    public string Render(string text, string language)
    {
        var sounds = GetSounds(language) ?? "murmur";
        return string.Create(text.Length, (text, sounds), static (buffer, state) =>
        {
            for (var i = 0; i < buffer.Length; i++)
            {
                var ch = state.text[i];
                // Microphones can relay a distant whisper with inaudible characters already marked by '~'.
                buffer[i] = char.IsWhiteSpace(ch) || ch is '.' or ',' or '!' or '?' or '-' or '…' or ':' or ';' or '~'
                    ? ch
                    : state.sounds[i % state.sounds.Length];
            }
        });
    }
}
