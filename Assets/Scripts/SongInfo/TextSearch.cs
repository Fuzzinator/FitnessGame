using System.Globalization;
using System.Linq;
using System.Text;

/// <summary>
/// Phrase search over title, artist and mapper that ignores capitals, accents and punctuation.
/// </summary>
public static class TextSearch
{
    public static bool Matches(string phrase, params string[] fields)
    {
        var wanted = Simplify(phrase);
        return wanted.Length == 0 || fields.Any(f => Simplify(f).Contains(wanted));
    }

    private static string Simplify(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        var result = new StringBuilder(text.Length);
        foreach (var c in text.Normalize(NormalizationForm.FormD))
        {
            if (char.IsLetterOrDigit(c))
            {
                result.Append(char.ToLowerInvariant(c));
            }
            else if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark &&
                     result.Length > 0 && result[result.Length - 1] != ' ')
            {
                result.Append(' ');
            }
        }

        return result.ToString().Trim();
    }
}
