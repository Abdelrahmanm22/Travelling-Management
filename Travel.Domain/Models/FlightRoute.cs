namespace Travel.Domain.Models
{
    /// <summary>
    /// Where a flight flies from and to. Each end is an airport code (or a city, typed freely) and every
    /// screen and document shows the pair the same way: "CAI → LXR".
    /// </summary>
    public static class FlightRoute
    {
        public const int MaxLength = 50;

        /// <summary>Trimmed, a three-letter code upper-cased, blank stored as null.</summary>
        public static string? Normalize(string? airport)
        {
            var value = airport?.Trim();
            if (string.IsNullOrEmpty(value)) return null;
            return value.Length == 3 ? value.ToUpperInvariant() : value;
        }

        /// <summary>Null when neither end is known; one known end still shows which side it is.</summary>
        public static string? Format(string? from, string? to) => (Normalize(from), Normalize(to)) switch
        {
            (null, null) => null,
            ({ } f, null) => $"{f} →",
            (null, { } t) => $"→ {t}",
            ({ } f, { } t) => $"{f} → {t}",
        };
    }
}
