using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Travel.Domain;
using Travel.Domain.Authorization;
using Travel.Domain.Models;
using Travel.Domain.Specifications.Bookings;
using Travel.Presentation.ViewModels;

namespace Travel.Presentation.Controllers
{
    /// <summary>
    /// The top bar's box: a booking code or a guest's name. It returns bookings only, and every result
    /// opens the booking page, so the same permission guards both.
    /// </summary>
    [Authorize(Policy = Permissions.Bookings.View)]
    public partial class SearchController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;

        public SearchController(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

        // "MUSB-000078", "musb 78" and plain "78" all name the same booking.
        [GeneratedRegex(@"^(?:musb)?[\s-]*0*(\d{1,9})$", RegexOptions.IgnoreCase)]
        private static partial Regex CodeQuery();

        public async Task<IActionResult> Index(string? q)
        {
            var query = q?.Trim() ?? string.Empty;
            var folded = SearchText.Fold(query);
            var code = CodeQuery().Match(query);

            var model = new SearchViewModel { Query = query };
            if (folded.Length < 2 && !code.Success)
                return View(model);

            var bookings = await _unitOfWork.Repository<Booking>().GetAllAsync(new BookingSearchSpec());
            var words = folded.Split(' ');
            var hits = new List<SearchHit>();

            foreach (var booking in bookings)
            {
                if (code.Success)
                {
                    var digits = new string(booking.Code.Where(char.IsDigit).ToArray());
                    if (int.TryParse(digits, out var number) && number == int.Parse(code.Groups[1].Value))
                        hits.Add(new SearchHit(booking, null));
                    continue;
                }

                var guest = booking.Guests
                    .OrderByDescending(g => g.IsLeadGuest)
                    .ThenBy(g => g.SortOrder)
                    .FirstOrDefault(g =>
                    {
                        var name = SearchText.Fold(g.FullName);
                        return words.All(word => name.Contains(word, StringComparison.Ordinal));
                    });

                if (guest is not null)
                    hits.Add(new SearchHit(booking, guest.IsLeadGuest ? null : guest.FullName));
                else if (booking.Code.Contains(query, StringComparison.OrdinalIgnoreCase))
                    hits.Add(new SearchHit(booking, null));
            }

            if (hits.Count == 1)
                return RedirectToAction("Details", "Booking", new { id = hits[0].Booking.Id });

            model.Total = hits.Count;
            model.Hits = hits.Take(SearchViewModel.Limit).ToList();
            return View(model);
        }
    }
}
