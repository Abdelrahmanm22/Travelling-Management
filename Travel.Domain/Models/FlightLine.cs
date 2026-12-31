using System.Globalization;

namespace Travel.Domain.Models
{
    /// <summary>Which end of a flight its recorded date belongs to.</summary>
    public enum FlightDay
    {
        /// <summary>International departures and domestic flights: the date the flight leaves.</summary>
        TakeOff,

        /// <summary>International arrivals: the date the guest lands, which is what the pickup needs.</summary>
        Landing,
    }

    /// <summary>The words a flight line needs when an end or a time is missing. The voucher passes its own language.</summary>
    public sealed record FlightWords(string Departs, string Lands, string From, string To)
    {
        public static FlightWords English { get; } = new("departs {0}", "lands {0}", "from {0}", "to {0}");
    }

    /// <summary>
    /// The one way a flight is written on every screen, export and voucher: date, flight number,
    /// from city, to city, take-off time, landing time — "26Nov MS58 Cairo Aswan 18:00 19:00".
    /// </summary>
    public static class FlightLine
    {
        /// <summary>
        /// The airports the entry forms suggest, and the city each code is written as. Any other code
        /// or city can be typed, and is shown as it was typed.
        /// </summary>
        public static readonly IReadOnlyList<(string Code, string City)> Airports = new[]
        {
            ("CAI", "Cairo"), ("SPX", "Cairo Sphinx"), ("HBE", "Alexandria Borg El Arab"), ("LXR", "Luxor"),
            ("ASW", "Aswan"), ("HRG", "Hurghada"), ("SSH", "Sharm El Sheikh"), ("RMF", "Marsa Alam"),
            ("ABS", "Abu Simbel"), ("GRU", "São Paulo"), ("GIG", "Rio de Janeiro"), ("BSB", "Brasília"),
            ("CNF", "Belo Horizonte"), ("MEX", "Mexico City"), ("SCL", "Santiago"), ("EZE", "Buenos Aires"),
            ("DXB", "Dubai"), ("AUH", "Abu Dhabi"), ("DOH", "Doha"), ("IST", "Istanbul"), ("ADD", "Addis Ababa"),
            ("CMN", "Casablanca"), ("AMM", "Amman"), ("LIS", "Lisbon"), ("MAD", "Madrid"), ("CDG", "Paris"),
            ("FCO", "Rome"),
        };

        private static readonly Dictionary<string, string> Cities =
            Airports.ToDictionary(a => a.Code, a => a.City, StringComparer.OrdinalIgnoreCase);

        /// <summary>The city for a listed airport code; anything else as it was typed; null when blank.</summary>
        public static string? City(string? airport) =>
            FlightRoute.Normalize(airport) is { } value
                ? Cities.TryGetValue(value, out var city) ? city : value
                : null;

        /// <summary>"26Nov". Portuguese gives "26nov".</summary>
        public static string Date(DateOnly date, CultureInfo? culture = null) =>
            date.ToString("ddMMM", culture ?? CultureInfo.InvariantCulture).Replace(".", "");

        /// <summary>
        /// The whole line, or null when there is no number, city or time — a date alone is not a flight.
        /// When the clock times cross midnight, the end that isn't on the recorded date is marked:
        /// "23:40(-1) 05:10" for an arrival that left the day before, "23:00 02:50(+1)" otherwise.
        /// </summary>
        public static string? Format(
            DateOnly date, string? flightNo, string? from, string? to, TimeOnly? takeOff, TimeOnly? landing,
            FlightDay dateIs, FlightWords? words = null, CultureInfo? culture = null)
        {
            words ??= FlightWords.English;

            var number = flightNo?.Trim();
            var origin = City(from);
            var destination = City(to);

            var parts = new List<string> { Date(date, culture) };
            if (!string.IsNullOrEmpty(number)) parts.Add(number);

            if (origin is not null && destination is not null) parts.Add($"{origin} {destination}");
            else if (origin is not null) parts.Add(string.Format(words.From, origin));
            else if (destination is not null) parts.Add(string.Format(words.To, destination));

            // A lone time is labelled, so it can't be read as the other one.
            if (takeOff is { } off && landing is { } on)
            {
                var overnight = on < off;
                parts.Add(Time(off) + (overnight && dateIs == FlightDay.Landing ? "(-1)" : ""));
                parts.Add(Time(on) + (overnight && dateIs == FlightDay.TakeOff ? "(+1)" : ""));
            }
            else if (takeOff is { } departs) parts.Add(string.Format(words.Departs, Time(departs)));
            else if (landing is { } lands) parts.Add(string.Format(words.Lands, Time(lands)));

            return parts.Count == 1 ? null : string.Join(" ", parts);
        }

        /// <summary>The booking's international arrival, on its landing date (else the package date).</summary>
        public static string? Arrival(Booking b, FlightWords? words = null, CultureInfo? culture = null) =>
            Format(b.FlightArrivalDate ?? b.ArrivalDate, b.ArrivalFlightNo, b.ArrivalFromAirport, b.ArrivalToAirport,
                b.ArrivalTakeOffTime, b.ArrivalTime, FlightDay.Landing, words, culture);

        /// <summary>The booking's international departure, on its take-off date (else the package date).</summary>
        public static string? Departure(Booking b, FlightWords? words = null, CultureInfo? culture = null) =>
            Format(b.FlightDepartureDate ?? b.DepartureDate, b.DepartureFlightNo, b.DepartureFromAirport, b.DepartureToAirport,
                b.DepartureTime, b.DepartureLandingTime, FlightDay.TakeOff, words, culture);

        private static string Time(TimeOnly time) => time.ToString(@"HH\:mm", CultureInfo.InvariantCulture);
    }
}
