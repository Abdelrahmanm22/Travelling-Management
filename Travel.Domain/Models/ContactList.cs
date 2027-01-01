namespace Travel.Domain.Models
{
    /// <summary>
    /// A booking's extra email addresses and phone numbers, each kept one per line in
    /// <see cref="Booking.GuestMoreEmails"/> and <see cref="Booking.GuestMorePhones"/>.
    /// </summary>
    public static class ContactList
    {
        public static IReadOnlyList<string> Split(string? stored) =>
            string.IsNullOrWhiteSpace(stored)
                ? Array.Empty<string>()
                : stored.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        /// <summary>Blanks and repeats dropped; null when nothing is left.</summary>
        public static string? Join(IEnumerable<string?> values)
        {
            var kept = values
                .Select(a => a?.Trim())
                .Where(a => !string.IsNullOrEmpty(a))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            return kept.Count == 0 ? null : string.Join('\n', kept);
        }
    }
}
