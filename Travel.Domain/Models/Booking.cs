using Travel.Domain.Enums;

namespace Travel.Domain.Models
{
    /// <summary>
    /// A guest booking against a <see cref="Package"/>. Its per-stay schedule (<see cref="Stays"/>) is
    /// generated from the package + arrival date, persisted as an editable starting point, and may be
    /// overridden by the operator.
    /// </summary>
    public class Booking : BaseModel, ICodedEntity
    {
        /// <summary>Auto-generated sequential reference, e.g. "MUSB-000001". Issued on create, never changed.</summary>
        public string Code { get; set; } = string.Empty;

        public string GuestEmail { get; set; } = string.Empty;
        /// <summary>Any further contact addresses, one per line (see <see cref="ContactList"/>). The voucher is
        /// still addressed to <see cref="GuestEmail"/>.</summary>
        public string? GuestMoreEmails { get; set; }
        public string GuestPhone { get; set; } = string.Empty;
        /// <summary>Any further numbers, one per line.</summary>
        public string? GuestMorePhones { get; set; }
        /// <summary>
        /// Nullable: bookings taken before nationalities became a lookup carry no value, and the
        /// operator fills one in the next time the booking is edited (the form requires it).
        /// </summary>
        public int? NationalityId { get; set; }
        public Nationality? Nationality { get; set; }

        /// <summary>Hotel grade this booking is sold at — a package can be sold as either.</summary>
        public PackageCategory Category { get; set; }

        /// <summary>
        /// A private arrangement: at every stay on its itinerary this booking gets its own arrival file
        /// in Block Services and never joins (or counts toward) the shared block for that destination,
        /// date and category. Toggling it simply moves the booking between groups — the block it leaves
        /// reads "Needs amendment" through the usual record mismatch.
        /// </summary>
        public bool IsPrivate { get; set; }

        /// <summary>
        /// The offer includes the guests' visa. A record only: it carries no price and never touches
        /// <see cref="GrandTotal"/>, the voucher, the supplier file or any report.
        /// </summary>
        public bool VisaIncluded { get; set; }

        /// <summary>
        /// Lifecycle. InProgress/Confirmed are derived by Block Services — see
        /// <see cref="Enums.BookingStatus"/> — so they are never set from the Create/Edit form
        /// (the AutoMapper profile ignores this property on the ViewModel → entity map).
        /// </summary>
        public BookingStatus Status { get; set; } = BookingStatus.InProgress;

        /// <summary>
        /// Saved with "Save as unfinished" while details were still missing; cleared by the first save
        /// that leaves nothing missing. While set, the booking has no voucher, no contract and can't be
        /// marked completed. It still counts for hotels, transfers, payments and reports.
        /// </summary>
        public bool IsUnfinished { get; set; }

        /// <summary>
        /// What an unfinished booking is still waiting for. Needs Guests and Stays.Rates loaded,
        /// like <see cref="GrandTotal"/>.
        /// </summary>
        public IReadOnlyList<string> MissingDetails()
        {
            var missing = new List<string>();
            if (string.IsNullOrWhiteSpace(GuestEmail)) missing.Add("email");
            if (string.IsNullOrWhiteSpace(GuestPhone)) missing.Add("phone");
            if (NationalityId is null) missing.Add("nationality");

            var unnamed = Guests.Count(g => string.IsNullOrWhiteSpace(g.FullName));
            if (unnamed > 0) missing.Add(unnamed == 1 ? "1 guest name" : $"{unnamed} guest names");

            var ageless = Guests.Count(g => g.Type != GuestType.Adult && g.Age is null);
            if (ageless > 0) missing.Add(ageless == 1 ? "1 child or infant age" : $"{ageless} child or infant ages");

            if (!IsPriced) missing.Add("price");
            return missing;
        }

        // All optional — flight details are often unknown when the booking is first taken.
        // The times are nullable rather than defaulted: a blank form field mapping onto a
        // non-nullable TimeOnly would silently store (and display) a real-looking 00:00.
        public string? ArrivalFlightNo { get; set; }
        public string? ArrivalFromAirport { get; set; }
        public string? ArrivalToAirport { get; set; }
        /// <summary>When the arrival flight lands.</summary>
        public TimeOnly? ArrivalTime { get; set; }
        /// <summary>When the arrival flight took off, on that airport's clock.</summary>
        public TimeOnly? ArrivalTakeOffTime { get; set; }
        public string? DepartureFlightNo { get; set; }
        public string? DepartureFromAirport { get; set; }
        public string? DepartureToAirport { get; set; }
        /// <summary>When the departure flight takes off.</summary>
        public TimeOnly? DepartureTime { get; set; }
        /// <summary>When the departure flight lands, on that airport's clock.</summary>
        public TimeOnly? DepartureLandingTime { get; set; }

        /// <summary>
        /// When the guest actually flies in/out — display only, and deliberately NOT
        /// <see cref="ArrivalDate"/>/<see cref="DepartureDate"/>, which are the package start/end
        /// and drive the itinerary generator and Block Services. Guests routinely fly in the night
        /// before and out after. Null means "same day as the package date" and renders as a fallback.
        /// </summary>
        public DateOnly? FlightArrivalDate { get; set; }
        public DateOnly? FlightDepartureDate { get; set; }

        public int Adults { get; set; } = 1;
        public int Children { get; set; }
        public int Infants { get; set; }

        // Sale price per person for each pax type, in the app currency (Travel.Presentation/Helpers/Money.cs).
        // Nullable because bookings taken before pricing existed carry none — the form requires a price for
        // every type with a count, but the column has to let those rows be.
        public decimal? AdultPrice { get; set; }
        public decimal? ChildPrice { get; set; }
        public decimal? InfantPrice { get; set; }

        /// <summary>Total travellers (PAX) — derived from the breakdown, not stored.</summary>
        public int Pax => Adults + Children + Infants;

        /// <summary>
        /// Nights across the whole itinerary — Σ <see cref="Stays"/>, the schedule being the single
        /// source of truth. Reads 0 when <c>Stays</c> wasn't included.
        /// </summary>
        public int TripNights => Stays.Sum(s => s.Nights);

        /// <summary>
        /// A stay carries chargeable extra nights with no room rates entered. Reads a loaded
        /// navigation like <see cref="Pax"/>, so it is <b>true for every booking</b> when
        /// <c>Stays.Rates</c> wasn't included — see <c>BookingWithDetailsSpec</c>.
        /// </summary>
        public bool HasUnpricedExtraNights => Stays.Any(s => !s.ExtraNightsArePriced);

        /// <summary>
        /// True once every pax type that has a count also carries a price, and every chargeable
        /// extra night has room rates. Extra nights are in here rather than silently contributing 0:
        /// a total that reads low is quoted to a client as the price.
        /// </summary>
        public bool IsPriced =>
            (Adults == 0 || AdultPrice.HasValue) &&
            (Children == 0 || ChildPrice.HasValue) &&
            (Infants == 0 || InfantPrice.HasValue) &&
            !HasUnpricedExtraNights;

        /// <summary>
        /// The pax component of the sale price. Null — not 0 — while the booking is unpriced, so a
        /// complimentary booking and one nobody has priced yet never render the same.
        /// </summary>
        public decimal? PaxTotal => IsPriced
            ? Adults * (AdultPrice ?? 0m) + Children * (ChildPrice ?? 0m) + Infants * (InfantPrice ?? 0m)
            : null;

        /// <summary>Chargeable nights beyond the generated schedule, priced per stay.</summary>
        public decimal ExtraNightsTotal => Stays.Sum(s => s.ExtraNightsTotal);

        public decimal ToursTotal => Tours.Sum(t => t.Total);

        /// <summary>
        /// What the client owes: pax + extra nights + tours. Null while unpriced — a partial figure
        /// would be read as the price and quoted. Computed like <see cref="Pax"/>, so EF cannot
        /// translate it: never use it in a specification's Criteria, and it reads 0 for the components
        /// whose navigation wasn't included.
        /// </summary>
        public decimal? GrandTotal => PaxTotal is { } pax ? pax + ExtraNightsTotal + ToursTotal : null;

        /// <summary>Payments less refunds. Always a real figure — an unpriced booking can still be paid.</summary>
        public decimal PaidTotal => Transactions.Sum(t => t.SignedAmount);

        /// <summary>Outstanding. Null while there is no total to owe against.</summary>
        public decimal? Balance => GrandTotal is { } total ? total - PaidTotal : null;

        /// <summary>Money recorded against no passenger on this booking.</summary>
        public decimal UnassignedPaid => Transactions
            .Where(t => Guests.All(g => g.Id != t.GuestId))
            .Sum(t => t.SignedAmount);

        /// <summary>
        /// One account per named passenger. A passenger owes the rate for their type plus the tours
        /// they are ticked on. Extra nights (priced per room) and tour seats with no name are shared
        /// equally by everyone except infants, to the cent. Needs Stays.Rates, Tours.Guests and
        /// Transactions loaded, like <see cref="GrandTotal"/>.
        /// </summary>
        public IReadOnlyList<PassengerAccount> PassengerAccounts()
        {
            var guests = Guests.OrderBy(g => g.SortOrder).ToList();
            decimal PaidBy(BookingGuest guest) => Transactions.Where(t => t.GuestId == guest.Id).Sum(t => t.SignedAmount);

            if (!IsPriced)
                return guests.Select(g => new PassengerAccount(g, null, PaidBy(g))).ToList();

            decimal ToursOf(BookingGuest guest) =>
                Tours.Where(t => t.Guests.Any(link => link.GuestId == guest.Id)).Sum(t => t.UnitPrice);

            var shared = ExtraNightsTotal + ToursTotal - guests.Sum(g => ToursOf(g));
            // Counted from the pax figures too, so a traveller not yet named isn't loaded onto the others.
            var sharers = Math.Max(guests.Count(g => g.Type != GuestType.Infant), Adults + Children);
            var cents = (long)Math.Round(shared * 100m);
            var each = sharers > 0 ? cents / sharers : 0;
            var leftover = sharers > 0 ? cents % sharers : 0;

            var accounts = new List<PassengerAccount>(guests.Count);
            foreach (var guest in guests)
            {
                var rate = guest.Type switch
                {
                    GuestType.Adult => AdultPrice,
                    GuestType.Child => ChildPrice,
                    _ => InfantPrice,
                } ?? 0m;

                var share = 0m;
                if (guest.Type != GuestType.Infant)
                {
                    share = (each + (leftover > 0 ? 1 : 0)) / 100m;
                    leftover--;
                }

                accounts.Add(new PassengerAccount(guest, rate + ToursOf(guest) + share, PaidBy(guest)));
            }

            return accounts;
        }

        /// <summary>The lead guest's name — the booking's display name across the app.</summary>
        public string LeadGuestName =>
            Guests.FirstOrDefault(g => g.IsLeadGuest)?.FullName
            ?? Guests.OrderBy(g => g.SortOrder).FirstOrDefault()?.FullName
            ?? "—";

        public int PackageId { get; set; }
        public Package Package { get; set; } = null!;

        public DateOnly ArrivalDate { get; set; }

        /// <summary>Computed and stored: arrival + package total (+ <see cref="ExtraNights"/>), or operator-entered for variable packages.</summary>
        public DateOnly DepartureDate { get; set; }

        /// <summary>Chosen cruise embark weekday — only meaningful for cruise packages with a Mon/Tue arrival (else null).</summary>
        public WeekDays? EmbarkDay { get; set; }

        public string? Notes { get; set; }

        /// <summary>True once the operator has hand-edited the generated schedule; blocks silent regeneration.</summary>
        public bool IsManuallyEdited { get; set; }

        /// <summary>Nights this booking runs beyond the package's sold total (Saturday auto-extension or manual edits). Chargeable.</summary>
        public int ExtraNights { get; set; }

        public string? ExtensionReason { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public ICollection<BookingStay> Stays { get; set; } = new List<BookingStay>();

        public ICollection<BookingGuest> Guests { get; set; } = new List<BookingGuest>();

        public ICollection<BookingRoom> Rooms { get; set; } = new List<BookingRoom>();

        public ICollection<BookingAttachment> Attachments { get; set; } = new List<BookingAttachment>();

        public ICollection<BookingTour> Tours { get; set; } = new List<BookingTour>();

        public ICollection<BookingTransaction> Transactions { get; set; } = new List<BookingTransaction>();

        public ICollection<BookingAuditEvent> AuditEvents { get; set; } = new List<BookingAuditEvent>();
    }
}
