using Microsoft.Extensions.Options;
using Travel.Domain.Enums;
using Travel.Domain.Models;
using Travel.Domain.Services.BlockServices;

namespace Travel.Presentation.Services.Vouchers
{
    /// <summary>The contact block printed on every voucher — appsettings "Voucher", not code.</summary>
    public sealed class VoucherOptions
    {
        public string ContactEmail { get; set; } = string.Empty;

        /// <summary>Instagram handles without the "@".</summary>
        public List<string> Instagram { get; set; } = new();

        /// <summary>Printed in the "Emergency contact" strip above the footer, in this order.</summary>
        public List<VoucherContactOptions> EmergencyContacts { get; set; } = new();
    }

    public sealed class VoucherContactOptions
    {
        public string Name { get; set; } = string.Empty;

        /// <summary>International format, as it should print: "+20 10 1836 8473".</summary>
        public string Phone { get; set; } = string.Empty;
    }

    /// <summary>
    /// Turns a booking into a <see cref="VoucherModel"/>. Needs the <c>BookingWithDetailsSpec</c> graph —
    /// <c>Stays.Destination</c> and <c>Guests</c> are read here, and a missing include renders an empty
    /// itinerary rather than throwing. The domestic flights come from the booking's arrival groups
    /// (<c>IBlockStatusService.GetForBookingAsync</c>), since they belong to the group, not the booking.
    /// </summary>
    public sealed class VoucherModelFactory
    {
        private readonly VoucherOptions _options;

        public VoucherModelFactory(IOptions<VoucherOptions> options) => _options = options.Value;

        public VoucherModel Build(
            Booking booking, IReadOnlyList<BookingBlockLine> blocks, VoucherLanguage language, DateOnly issuedOn)
        {
            var t = VoucherText.For(language);

            var stays = booking.Stays.OrderBy(s => s.SortOrder).ThenBy(s => s.CheckInDate).ToList();
            var fromCity = stays.FirstOrDefault()?.Destination?.Name?.Trim() ?? booking.Package?.Name?.Trim() ?? "—";
            var toCity = stays.LastOrDefault()?.Destination?.Name?.Trim() ?? fromCity;

            var arrivalDate = booking.FlightArrivalDate ?? booking.ArrivalDate;
            var departureDate = booking.FlightDepartureDate ?? booking.DepartureDate;

            var guests = booking.Guests
                .OrderByDescending(g => g.IsLeadGuest)
                .ThenBy(g => g.SortOrder)
                .Select(g => new VoucherGuest(
                    g.FullName.Trim(),
                    Initials(g.FullName),
                    g.Age is { } age && g.Type != GuestType.Adult
                        ? $"{t.GuestType(g.Type)} · {string.Format(t.YearsShort, age)}"
                        : t.GuestType(g.Type),
                    g.IsLeadGuest))
                .ToList();

            var leadName = guests.FirstOrDefault()?.Name ?? booking.LeadGuestName;

            var timeline = new List<VoucherTimelineItem>
            {
                new(VoucherTimelineKind.Arrival, arrivalDate.ToString("dd"), t.MonthShort(arrivalDate),
                    string.Format(t.ArrivalIn, fromCity), FlightLine(t, booking.ArrivalFlightNo, FlightRoute.Format(booking.ArrivalFromAirport, booking.ArrivalToAirport), booking.ArrivalTime, t.Lands),
                    t.ArrivalTag, null, null),
            };

            foreach (var stay in stays)
            {
                var checkOut = stay.CheckInDate.AddDays(stay.Nights);
                var hotel = string.IsNullOrWhiteSpace(stay.HotelName)
                    ? (stay.IsCruise ? t.ShipToConfirm : t.HotelToConfirm)
                    : stay.HotelName.Trim();

                timeline.Add(new(VoucherTimelineKind.Stay, stay.CheckInDate.ToString("dd"), t.MonthShort(stay.CheckInDate),
                    stay.Destination?.Name?.Trim() ?? "—", hotel,
                    stay.IsCruise ? t.CruiseTag : null, t.Nights(stay.Nights), t.Range(stay.CheckInDate, checkOut),
                    DomesticFlightLines(t, booking, stay, blocks)));
            }

            timeline.Add(new(VoucherTimelineKind.Departure, departureDate.ToString("dd"), t.MonthShort(departureDate),
                string.Format(t.DepartureFrom, toCity), FlightLine(t, booking.DepartureFlightNo, FlightRoute.Format(booking.DepartureFromAirport, booking.DepartureToAirport), booking.DepartureTime, t.Departs),
                t.DepartureTag, null, null));

            var pax = new List<string> { t.Adults(booking.Adults) };
            if (booking.Children > 0) pax.Add(t.Children(booking.Children));
            if (booking.Infants > 0) pax.Add(t.Infants(booking.Infants));

            return new VoucherModel(
                Text: t,
                BookingCode: booking.Code,
                LeadGuestName: leadName,
                IssuedOn: t.Date(issuedOn),
                Stars: (int)booking.Category,
                CategoryLabel: $"{(int)booking.Category} ★",
                TravellersLabel: t.TravellerCount(booking.Pax),
                NightsLabel: t.Nights(booking.TripNights),
                StaysSummary: $"{t.Stays(stays.Count)} · {t.Nights(booking.TripNights)}",
                PaxSummary: string.Join(" · ", pax),
                // Completed bookings already ran; only the derived "not yet confirmed" state warns.
                IsPending: booking.Status == BookingStatus.InProgress,
                Arrival: new VoucherFlight(t.LongDate(arrivalDate), FlightLine(t, booking.ArrivalFlightNo, FlightRoute.Format(booking.ArrivalFromAirport, booking.ArrivalToAirport), booking.ArrivalTime, t.Lands)),
                Departure: new VoucherFlight(t.LongDate(departureDate), FlightLine(t, booking.DepartureFlightNo, FlightRoute.Format(booking.DepartureFromAirport, booking.DepartureToAirport), booking.DepartureTime, t.Departs)),
                Timeline: timeline,
                Guests: guests,
                ContactEmail: _options.ContactEmail,
                Instagram: _options.Instagram,
                EmergencyContacts: _options.EmergencyContacts
                    .Where(c => !string.IsNullOrWhiteSpace(c.Name) && !string.IsNullOrWhiteSpace(c.Phone))
                    .Select(c => new VoucherContact(c.Name.Trim(), c.Phone.Trim()))
                    .ToList());
        }

        private static IReadOnlyList<string>? DomesticFlightLines(
            VoucherText t, Booking booking, BookingStay stay, IReadOnlyList<BookingBlockLine> blocks)
        {
            // Every block line carries this booking's own category, so destination + date picks the group.
            var flights = blocks
                .FirstOrDefault(b => b.DestinationId == stay.DestinationId && b.CheckInDate == stay.CheckInDate)
                ?.Status.FlightsFor(booking.Id) ?? new List<BlockFlightLine>();

            if (flights.Count > 0)
                return flights
                    .Select(f => string.Format(t.DomesticFlight, f.Route is null ? f.FlightNumber : $"{f.FlightNumber} · {f.Route}",
                        f.FlightDate.ToString("dd MMM", t.Culture).Replace(".", ""), f.FlightTime.ToString("HH:mm")))
                    .ToList();

            return stay.RequiresDomesticFlight ? new[] { t.DomesticFlightToFollow } : null;
        }

        /// <summary>"Flight MS 774 · GRU → CAI · lands 03:40" — any part may be missing; all missing reads "to follow".</summary>
        private static string FlightLine(VoucherText t, string? flightNo, string? route, TimeOnly? time, string timeFormat)
        {
            var parts = new List<string>();
            if (!string.IsNullOrWhiteSpace(flightNo)) parts.Add($"{t.Flight} {flightNo.Trim()}");
            if (route is not null) parts.Add(route);
            if (time is { } tm) parts.Add(string.Format(timeFormat, tm.ToString("HH:mm")));
            return parts.Count == 0 ? t.FlightToFollow : string.Join(" · ", parts);
        }

        private static string Initials(string fullName)
        {
            var parts = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return parts.Length switch
            {
                0 => "?",
                1 => parts[0][..1].ToUpperInvariant(),
                _ => (parts[0][..1] + parts[^1][..1]).ToUpperInvariant(),
            };
        }
    }
}
