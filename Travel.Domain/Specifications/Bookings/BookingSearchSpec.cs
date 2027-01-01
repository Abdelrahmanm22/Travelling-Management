using Travel.Domain.Enums;
using Travel.Domain.Models;

namespace Travel.Domain.Specifications.Bookings
{
    /// <summary>Every booking with its guests' names — what the top-bar search looks through.</summary>
    public class BookingSearchSpec : BaseSpecifications<Booking>
    {
        public BookingSearchSpec()
        {
            AddInclude("Guests");
            SetOrderByDesc(b => b.ArrivalDate);
        }

        /// <summary>
        /// Live bookings whose dates overlap <paramref name="from"/>–<paramref name="to"/>, other than
        /// <paramref name="exceptId"/> — what a booking being saved is compared with.
        /// </summary>
        public BookingSearchSpec(int exceptId, DateOnly from, DateOnly to)
            : base(b => b.Id != exceptId
                     && b.Status != BookingStatus.Cancelled
                     && b.ArrivalDate < to
                     && b.DepartureDate > from)
        {
            AddInclude("Guests");
            SetOrderByDesc(b => b.ArrivalDate);
        }
    }
}
