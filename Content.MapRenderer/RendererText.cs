using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Linguini.Bundle;
using Linguini.Bundle.Builder;
using Linguini.Shared.Types.Bundle;

namespace Content.MapRenderer;

// Interactive CLI prompts are needed before the game and its IoC container start.
internal static class RendererText
{
    private static readonly FluentBundle Bundle = Load();

    private static FluentBundle Load()
    {
        var language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ru" ? "ru-RU" : "en-US";
        using var stream = typeof(RendererText).Assembly.GetManifestResourceStream($"renderer.{language}.ftl")
            ?? throw new InvalidOperationException(language);
        using var reader = new StreamReader(stream);
        return LinguiniBuilder.Builder()
            .CultureInfo(CultureInfo.GetCultureInfo(language))
            .AddResource(reader.ReadToEnd())
            .SetUseIsolating(false)
            .UncheckedBuild();
    }

    public static string Get(string id, params (string Key, object Value)[] variables)
    {
        var args = new Dictionary<string, IFluentType>();
        foreach (var (key, value) in variables)
            args.Add(key, new FluentString(value.ToString().AsSpan()));
        return Bundle.GetMessage("map-renderer-" + id, null, args);
    }
}
