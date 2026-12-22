namespace Bridge.Tests;

public static class TextChecks
{
    /// <summary>True if the text contains half of an emoji (a surrogate without its partner).</summary>
    public static bool HasBrokenSurrogate(string text)
    {
        for (var i = 0; i < text.Length; i++)
        {
            if (char.IsHighSurrogate(text[i]))
            {
                if (i + 1 >= text.Length || !char.IsLowSurrogate(text[i + 1]))
                    return true;

                i++; // skip the valid low surrogate
            }
            else if (char.IsLowSurrogate(text[i]))
            {
                return true;
            }
        }

        return false;
    }
}
