namespace Travel.Domain.Models
{
    /// <summary>
    /// Where a flight flies from and to. Each end is an airport code (or a city, typed freely);
    /// <see cref="FlightLine"/> writes them out.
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
    }
}
