namespace Content.Shared.Localizations;

public sealed partial class ContentLocalizationManager
{
    // RU-PLURAL($count, "секунда", "секунды", "секунд"[, "секунды"])
    // The fourth form is optional and applies to fractions. The number itself stays in the message.
    private static ILocValue FormatRussianPlural(LocArgs args)
    {
        if (args.Args.Count is not (4 or 5))
            throw new ArgumentException("RU-PLURAL expects a count and three or four forms.");

        return RussianForm(args.Args[0]) switch
        {
            PluralForm.One => args.Args[1],
            PluralForm.Few => args.Args[2],
            PluralForm.Fraction when args.Args.Count == 5 => args.Args[4],
            PluralForm.Fraction => args.Args[2],
            _ => args.Args[3],
        };
    }

    private enum PluralForm { One, Few, Many, Fraction }

    private static PluralForm RussianForm(ILocValue value)
    {
        // Most callers pass a Fluent number. NATURALFIXED and TOSTRING produce text.
        var count = value switch
        {
            LocValueNumber number => number.Value,
            LocValueString text => ParseRussianCount(text.Value),
            _ => double.NaN,
        };
        if (!double.IsFinite(count))
            return PluralForm.Many;

        count = Math.Abs(count);
        if (count != Math.Truncate(count))
            return PluralForm.Fraction;
        if (count % 100 is >= 11 and <= 14)
            return PluralForm.Many;

        return (count % 10) switch
        {
            1 => PluralForm.One,
            >= 2 and <= 4 => PluralForm.Few,
            _ => PluralForm.Many,
        };
    }

    private static double ParseRussianCount(string text)
    {
        // N0 / N2 can group thousands with a space, a nonbreaking space or a narrow nonbreaking space.
        var digits = text.Replace(" ", "").Replace("\u00A0", "").Replace("\u202F", "");
        return UserInputParser.TryDouble(digits, out var count) ? count : double.NaN;
    }

    private static ILocValue FormatManyRu(LocArgs args)
    {
        if (args.Args[0] is not LocValueString word || RussianForms(word.Value) is not { } forms)
            return args.Args[0];

        return new LocValueString(RussianForm(args.Args[1]) switch
        {
            PluralForm.One => forms.One,
            PluralForm.Few or PluralForm.Fraction => forms.Few,
            _ => forms.Many,
        });
    }

    private static ILocValue FormatMakePluralRu(LocArgs args)
    {
        if (args.Args[0] is not LocValueString word || RussianForms(word.Value) is not { } forms)
            return args.Args[0];

        return new LocValueString(forms.Plural);
    }

    // Compatibility with Corvax and SS220 MANY / MAKEPLURAL calls. Unknown names can be
    // multi-word phrases or already inflected. Use RU-PLURAL for context-specific forms.
    private static (string One, string Few, string Many, string Plural)? RussianForms(string word)
    {
        return word switch
        {
            "секунда" or "секунды" or "секунд" => ("секунда", "секунды", "секунд", "секунды"),
            "секунду" => ("секунду", "секунды", "секунд", "секунды"),
            "минута" or "минуты" or "минут" => ("минута", "минуты", "минут", "минуты"),
            "минуту" => ("минуту", "минуты", "минут", "минуты"),
            "час" or "часа" or "часов" => ("час", "часа", "часов", "часы"),
            "день" or "дня" or "дней" => ("день", "дня", "дней", "дни"),
            "раз" or "раза" => ("раз", "раза", "раз", "разы"),
            "предмет" or "предмета" or "предметов" => ("предмет", "предмета", "предметов", "предметы"),
            "игрок" or "игрока" or "игроков" => ("игрок", "игрока", "игроков", "игроки"),
            "человек" or "человека" => ("человек", "человека", "человек", "люди"),
            "лист" or "листа" or "листов" => ("лист", "листа", "листов", "листы"),
            "единица" or "единицы" or "единиц" => ("единица", "единицы", "единиц", "единицы"),
            "штука" or "штуки" or "штук" => ("штука", "штуки", "штук", "штуки"),
            _ => null,
        };
    }
}
