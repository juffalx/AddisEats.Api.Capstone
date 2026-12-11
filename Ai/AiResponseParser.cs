using System.Text.Json;
using System.Text.Json.Serialization;
using AddisEats.Api.Common;

namespace AddisEats.Api.Ai;

// Everything is nullable: the model's reply is untrusted.
public class AiClassification
{
    public string? Category { get; set; }
    public double? Confidence { get; set; }
}

public static class AiResponseParser
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        NumberHandling = JsonNumberHandling.AllowReadingFromString
    };

    public static Result<Classification> Parse(string? raw)
    {
        // 1. it may be wrapped in a code fence, or start with "Sure! Here is..."
        var json = ExtractJsonBlock(raw);

        // 2. it may not be JSON at all
        AiClassification? parsed = null;
        if (json is not null)
        {
            try { parsed = JsonSerializer.Deserialize<AiClassification>(json, Options); }
            catch (JsonException) { parsed = null; }
        }

        if (parsed is null)
            return Result<Classification>.Fail("AI_UNPARSEABLE", "Could not read the response.", 502);

        // 3. the category may not be one of ours.
        var name = Enum.GetNames<ComplaintCategory>().FirstOrDefault(n =>
            string.Equals(n, parsed.Category?.Trim(), StringComparison.OrdinalIgnoreCase));

        var coerced = name is null;
        var category = coerced ? ComplaintCategory.Other : Enum.Parse<ComplaintCategory>(name!);

        // 4. the confidence may be missing or absurd (1.5, -3, NaN)
        var confidence = parsed.Confidence is double c && !double.IsNaN(c)
            ? Math.Clamp(c, 0d, 1d)
            : 0d;

        if (coerced) confidence = 0d;

        return Result<Classification>.Ok(new Classification(category, confidence));
    }

    public static string? ExtractJsonBlock(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;

        var start = raw.IndexOf('{');
        var end = raw.LastIndexOf('}');
        return start >= 0 && end > start ? raw[start..(end + 1)] : null;
    }
}

public record ParseProbe(string Raw);