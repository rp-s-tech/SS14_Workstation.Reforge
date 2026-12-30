using System.Text.Json;
using System.Text.Json.Nodes;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.PixelFormats;

namespace Content.Packaging.Sprites;

internal static class SpriteValidation
{
    // Validate the effective RSI, including states inherited from upstream.
    internal static void Validate(string path, JsonObject meta, Func<string, byte[]> readPng)
    {
        if (Integer(meta, "version", path) != 1)
            throw new InvalidDataException($"{path}: unsupported RSI version, expected 1.");

        foreach (var key in new[] { "license", "copyright" })
        {
            if (meta[key] is not JsonValue field || !field.TryGetValue<string>(out var value) ||
                string.IsNullOrWhiteSpace(value))
                throw new InvalidDataException($"{path}: missing or empty {key}.");
        }

        if (meta["size"] is not JsonObject size)
            throw new InvalidDataException($"{path}: missing RSI frame size.");
        var width = Integer(size, "x", path);
        var height = Integer(size, "y", path);
        if (width <= 0 || height <= 0)
            throw new InvalidDataException($"{path}: invalid RSI frame size {width}x{height}.");

        if (meta["states"] is not JsonArray { Count: > 0 } states)
            throw new InvalidDataException($"{path}: expected a non-empty states array.");

        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var node in states)
        {
            if (node is not JsonObject state || state["name"] is not JsonValue id ||
                !id.TryGetValue<string>(out var name) || string.IsNullOrWhiteSpace(name) ||
                name is "." or ".." || name.IndexOfAny(['/', '\\', ':', '\0']) >= 0)
                throw new InvalidDataException($"{path}: invalid RSI state name.");
            if (!names.Add(name))
                throw new InvalidDataException($"{path}: duplicate or case-colliding state '{name}'.");

            var file = $"{path}/{name}.png";
            var required = FrameCount(state, file);
            int sheetWidth, sheetHeight;
            try
            {
                (sheetWidth, sheetHeight) = Dimensions(readPng(name));
            }
            catch (Exception e) when (e is IOException or InvalidDataException or KeyNotFoundException)
            {
                throw new InvalidDataException($"{file}: {e.Message}", e);
            }

            if (sheetWidth % width != 0 || sheetHeight % height != 0)
                throw new InvalidDataException($"{file}: {sheetWidth}x{sheetHeight} is not a multiple of {width}x{height}.");

            // Robust reads row-major and permits unused slots at the end of the sheet.
            var capacity = (long) (sheetWidth / width) * (sheetHeight / height);
            if (required > capacity)
                throw new InvalidDataException($"{file}: expected {required} frames, sheet fits only {capacity}.");
        }
    }

    internal static (int Width, int Height) Dimensions(byte[] png)
    {
        try
        {
            // Decode all pixels, since a valid IHDR alone cannot guarantee a usable texture.
            using var image = Image.Load<Rgba32>(png);
            if (image.Metadata.DecodedImageFormat is not PngFormat || image.Frames.Count != 1)
                throw new InvalidDataException("Expected a single PNG image.");
            return (image.Width, image.Height);
        }
        catch (Exception e) when (e is ImageFormatException or NotSupportedException)
        {
            throw new InvalidDataException("Could not decode PNG.", e);
        }
    }

    private static int FrameCount(JsonObject state, string file)
    {
        var directions = state.ContainsKey("directions") ? Integer(state, "directions", file) : 1;
        if (directions is not (1 or 4 or 8))
            throw new InvalidDataException($"{file}: expected 1, 4 or 8 directions, got {directions}.");
        if (!state.TryGetPropertyValue("delays", out var delays))
            return directions;
        if (delays is not JsonArray rows || rows.Count != directions)
            throw new InvalidDataException($"{file}: expected one delay array per direction ({directions}).");

        var count = 0;
        double? duration = null;
        foreach (var row in rows)
        {
            if (row is not JsonArray { Count: > 0 } frames)
                throw new InvalidDataException($"{file}: expected a non-empty delay array.");

            var seconds = 0d;
            foreach (var frame in frames)
            {
                if (frame?.GetValueKind() != JsonValueKind.Number)
                    throw new InvalidDataException($"{file}: expected a numeric frame delay.");
                var delay = frame.Deserialize<double>();
                var value = (float) delay;
                if (!float.IsFinite(value) || value <= 0)
                    throw new InvalidDataException($"{file}: expected a positive finite delay.");

                // RSIResource.FoldDelays truncates to integer milliseconds for multiple directions.
                if (directions > 1 && value * 1000 < 1)
                    throw new InvalidDataException($"{file}: delay rounds down to zero milliseconds.");
                seconds += delay;
            }

            if (directions > 1 && seconds * 1000 > int.MaxValue)
                throw new InvalidDataException($"{file}: animation duration exceeds the client millisecond range.");
            duration ??= Math.Round(seconds, 3);
            if (Math.Round(seconds, 3) != duration)
                throw new InvalidDataException($"{file}: mismatched durations across directions.");
            count = checked(count + frames.Count);
        }

        return count;
    }

    private static int Integer(JsonObject obj, string key, string path)
    {
        if (obj[key] is not JsonValue field || !field.TryGetValue<int>(out var value))
            throw new InvalidDataException($"{path}: expected integer {key}.");
        return value;
    }
}
