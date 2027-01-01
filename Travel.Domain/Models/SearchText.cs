using System.Globalization;
using System.Text;

namespace Travel.Domain.Models
{
    /// <summary>One spelling for comparing names: no accents, no capitals, single spaces.</summary>
    public static class SearchText
    {
        public static string Fold(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return string.Empty;

            var letters = new StringBuilder();
            foreach (var ch in value.Normalize(NormalizationForm.FormD))
                if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                    letters.Append(char.IsWhiteSpace(ch) ? ' ' : char.ToLowerInvariant(ch));

            return string.Join(' ', letters.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
        }
    }
}
