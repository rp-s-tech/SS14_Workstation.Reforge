using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Content.MapRenderer.Extensions;

namespace Content.MapRenderer;

public sealed class CommandLineArguments
{
    public List<string> Maps { get; set; } = new();
    public OutputFormat Format { get; set; } = OutputFormat.png;
    public bool ExportViewerJson { get; set; } = false;
    public string OutputPath { get; set; } = DirectoryExtensions.MapImages().FullName;
    public bool ArgumentsAreFileNames { get; set; } = false;
    public bool ShowMarkers { get; set; } = false;
    public bool OutputParallax { get; set; } = false;

    public static bool TryParse(IReadOnlyList<string> args, [NotNullWhen(true)] out CommandLineArguments? parsed)
    {
        parsed = new CommandLineArguments();

        if (args.Count == 0)
        {
            PrintHelp();
            //Returns true here so the user can select what maps they want to render
            return true;
        }

        using var enumerator = args.GetEnumerator();

        while (enumerator.MoveNext())
        {
            var argument = enumerator.Current;
            switch (argument)
            {
                case "--format":
                    enumerator.MoveNext();

                    if (!Enum.TryParse<OutputFormat>(enumerator.Current, out var format))
                    {
                        Console.WriteLine(RendererText.Get("format", ("option", argument)));
                        parsed = null;
                        return false;
                    }

                    parsed.Format = format;
                    break;

                case "--viewer":
                    parsed.ExportViewerJson = true;
                    break;

                case "-o":
                case "--output":
                    enumerator.MoveNext();
                    parsed.OutputPath = enumerator.Current;
                    break;

                case "-f":
                case "--files":
                    parsed.ArgumentsAreFileNames = true;
                    break;

                case "-m":
                case "--markers":
                    parsed.ShowMarkers = true;
                    break;

                case "-h":
                case "--help":
                    PrintHelp();
                    return false;

                case "--parallax":
                    parsed.OutputParallax = true;
                    break;

                default:
                    if (argument.StartsWith('-'))
                    {
                        Console.WriteLine(RendererText.Get("unknown", ("option", argument)));
                        return false;
                    }

                    parsed.Maps.Add(argument);
                    break;
            }
        }

        if (parsed.ArgumentsAreFileNames && parsed.Maps.Count == 0)
        {
            Console.WriteLine(RendererText.Get("files"));
            PrintHelp();
            return false;
        }

        return true;
    }

    public static void PrintHelp()
    {
        Console.WriteLine(RendererText.Get("help"));
    }
}

public sealed class CommandLineArgumentException : Exception
{
    public CommandLineArgumentException(string? message) : base(message)
    {
    }
}

[SuppressMessage("ReSharper", "InconsistentNaming")]
public enum OutputFormat
{
    png,
    webp
}
