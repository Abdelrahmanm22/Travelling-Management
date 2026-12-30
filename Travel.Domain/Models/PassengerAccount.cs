namespace Travel.Domain.Models
{
    /// <summary>What one passenger owes and has paid. <see cref="Due"/> is null while the booking is unpriced.</summary>
    public sealed record PassengerAccount(BookingGuest Guest, decimal? Due, decimal Paid)
    {
        public decimal? Balance => Due is { } due ? due - Paid : null;
    }
}
