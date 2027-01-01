using Travel.Domain.Models;

namespace Travel.Presentation.ViewModels
{
    public class SearchViewModel
    {
        public string Query { get; set; } = string.Empty;

        /// <summary>The first <see cref="Limit"/> matches, latest arrival first.</summary>
        public IReadOnlyList<SearchHit> Hits { get; set; } = new List<SearchHit>();

        public int Total { get; set; }

        public const int Limit = 50;
    }

    /// <param name="MatchedGuest">The traveller who matched, when that isn't the lead guest.</param>
    public sealed record SearchHit(Booking Booking, string? MatchedGuest);
}
