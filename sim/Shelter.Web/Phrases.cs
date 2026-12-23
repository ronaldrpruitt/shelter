using Shelter.Logic.Resources;

/// <summary>Turns the names and refusals of the rules into words for the screen.</summary>
internal static class Phrases
{
    public static string NameOf(ResourceKind kind)
    {
        return kind == ResourceKind.LifeSupport ? "Water" : kind.ToString();
    }

    /// <summary>Capital letter in front, full stop behind. Nothing stays nothing.</summary>
    public static string Sentence(string text)
    {
        if (string.IsNullOrEmpty(text)) return "";
        string fullStop = text.EndsWith(".") ? "" : ".";
        return char.ToUpperInvariant(text[0]) + text.Substring(1) + fullStop;
    }
}
