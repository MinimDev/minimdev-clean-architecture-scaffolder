namespace ArchStudio.Services;

/// <summary>
/// Lightweight English pluralizer for C# entity names, table names, and route segments.
/// </summary>
public static class Pluralizer
{
    private static readonly Dictionary<string, string> Irregulars = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Person"] = "People",
        ["Child"] = "Children",
        ["Index"] = "Indices",
        ["Datum"] = "Data",
        ["Data"] = "Data",
        ["Equipment"] = "Equipment",
        ["Information"] = "Information",
        ["Feedback"] = "Feedback",
        ["Metadata"] = "Metadata",
        ["Series"] = "Series",
        ["Species"] = "Species",
        ["Fish"] = "Fish",
        ["Sheep"] = "Sheep",
        ["Inventory"] = "Inventories",
        ["Category"] = "Categories",
        ["Company"] = "Companies",
        ["Currency"] = "Currencies",
        ["Country"] = "Countries",
        ["City"] = "Cities",
        ["Audit"] = "Audits",
        ["Status"] = "Statuses",
        ["Address"] = "Addresses"
    };

    public static string Pluralize(string? word)
    {
        if (string.IsNullOrWhiteSpace(word))
            return string.Empty;

        var trimmed = word.Trim();

        if (Irregulars.TryGetValue(trimmed, out var irregular))
            return PreserveCase(trimmed, irregular);

        if (trimmed.Length == 1)
            return trimmed + "s";

        var lower = trimmed.ToLowerInvariant();

        // Consonant + y -> ies (Category -> Categories), Vowel + y -> ys (Key -> Keys)
        if (lower.EndsWith('y'))
        {
            var beforeY = lower[^2];
            if (!IsVowel(beforeY))
                return trimmed[..^1] + "ies";
            return trimmed + "s";
        }

        // Sibilants -> es (Box -> Boxes, Branch -> Branches, Watch -> Watches, Dish -> Dishes, Status -> Statuses)
        if (lower.EndsWith("s", StringComparison.Ordinal) ||
            lower.EndsWith("ss", StringComparison.Ordinal) ||
            lower.EndsWith("sh", StringComparison.Ordinal) ||
            lower.EndsWith("ch", StringComparison.Ordinal) ||
            lower.EndsWith("x", StringComparison.Ordinal) ||
            lower.EndsWith("z", StringComparison.Ordinal))
        {
            return trimmed + "es";
        }

        return trimmed + "s";
    }

    private static bool IsVowel(char c) => c is 'a' or 'e' or 'i' or 'o' or 'u';

    private static string PreserveCase(string original, string replacement)
    {
        if (original.All(char.IsUpper))
            return replacement.ToUpperInvariant();
        if (char.IsUpper(original[0]))
            return char.ToUpperInvariant(replacement[0]) + replacement[1..];
        return replacement.ToLowerInvariant();
    }
}
