using ClosedXML.Excel;
using Travel.Domain.Enums;
using Travel.Domain.Services.BlockServices;

namespace Travel.Presentation.Services
{
    /// <summary>
    /// Formatting shared by every .xlsx exporter, so a booking sheet and a block file can't drift
    /// apart on how they spell a room type, a guest type or a flight.
    /// </summary>
    public static class ExcelFormat
    {
        public const string ContentType =
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

        public static readonly XLColor HeaderFill = XLColor.FromHtml("#EFF2F7");
        public static readonly XLColor MutedText = XLColor.FromHtml("#495057");

        public static string RoomTypeText(RoomType type) => type switch
        {
            RoomType.Single => "SGL",
            RoomType.Double => "DBL",
            _ => "TRP"
        };

        public static string GuestTypeText(GuestType type) => type switch
        {
            GuestType.Adult => "Adult",
            GuestType.Child => "Child (6-12)",
            _ => "Infant (0-5)"
        };

        public static string CategoryText(PackageCategory category) =>
            category == PackageCategory.FiveStars ? "5 stars" : "4 stars";

        public static string BlockStatusText(BlockStatus status) => status switch
        {
            BlockStatus.InProgress => "In progress",
            BlockStatus.Confirmed => "Confirmed",
            BlockStatus.NeedsAmendment => "Needs amendment",
            _ => "Not booked"
        };

        public static string BookingStatusText(BookingStatus status) => status switch
        {
            BookingStatus.Confirmed => "Confirmed",
            BookingStatus.Completed => "Completed",
            BookingStatus.Cancelled => "Cancelled",
            _ => "In progress"
        };

        public static string PaymentMethodText(PaymentMethod method) => method switch
        {
            PaymentMethod.BankTransfer => "Bank transfer",
            PaymentMethod.CreditCard => "Credit card",
            _ => "Cash"
        };

        public static string TransactionTypeText(TransactionType type) =>
            type == TransactionType.Refund ? "Refund" : "Payment";

        public static string SafeEntryTypeText(SafeEntryType type) => type switch
        {
            SafeEntryType.Withdrawal => "Withdrawal",
            SafeEntryType.Expense => "Expense",
            _ => "Deposit"
        };

        public static string ExpenseBasisText(ExpenseBasis basis) =>
            basis == ExpenseBasis.PerPax ? "Per pax" : "Per room";

        /// <summary>
        /// Every part is optional. <paramref name="flightDate"/> is the actual flight day and falls
        /// back to the package date — but only once something else about the flight is known, so a
        /// booking with no flight details doesn't show a date it never recorded.
        /// </summary>
        public static string FormatFlight(string? flightNo, string? route, DateOnly? flightDate, DateOnly packageDate, TimeOnly? time)
        {
            if (string.IsNullOrWhiteSpace(flightNo) && route is null && flightDate is null && time is null)
                return "—";

            var when = $"{flightDate ?? packageDate:dd MMM}" + (time is { } t ? $" {t:HH\\:mm}" : "");
            var flight = string.Join(" · ", new[] { flightNo?.Trim(), route }.Where(p => !string.IsNullOrEmpty(p)));
            return flight.Length == 0 ? when : $"{flight} · {when}";
        }

        public static string FormatRooms(IReadOnlyList<RoomTally> rooms) =>
            rooms.Count == 0 ? "—" : string.Join(" + ", rooms.Select(r => $"{r.Quantity} {RoomTypeText(r.Type)}"));

        /// <summary>Excel rejects sheet names over 31 chars or containing []:*?/\.</summary>
        public static string SheetName(string value, string fallback)
        {
            var cleaned = new string(value.Where(c => !"[]:*?/\\".Contains(c)).ToArray()).Trim();
            if (string.IsNullOrEmpty(cleaned)) cleaned = fallback;
            return cleaned.Length <= 31 ? cleaned : cleaned[..31];
        }

        /// <summary>Names are operator-entered free text and may carry stray whitespace.</summary>
        public static string SanitizeFileName(string value, string fallback)
        {
            var invalid = Path.GetInvalidFileNameChars().Concat(new[] { ' ' }).ToArray();
            var cleaned = new string(value.Trim().Select(c => invalid.Contains(c) ? '-' : c).ToArray());
            return string.IsNullOrWhiteSpace(cleaned) ? fallback : cleaned;
        }

        /// <summary>Writes a bold, filled, bottom-bordered header row starting at column 1.</summary>
        public static void WriteHeaderRow(IXLWorksheet sheet, int row, params string[] headers)
        {
            for (var c = 0; c < headers.Length; c++)
            {
                var cell = sheet.Cell(row, c + 1);
                cell.Value = headers[c];
                cell.Style.Font.Bold = true;
                cell.Style.Fill.BackgroundColor = HeaderFill;
                cell.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
            }
        }

        /// <summary>
        /// A merged, centered group header spanning several columns — e.g. ARRIVAL over three columns,
        /// sitting above its own sub-headers. Returns the merged cell so the caller can tweak it.
        /// </summary>
        public static IXLCell WriteGroupHeader(IXLWorksheet sheet, int row, int startColumn, int span, string text, XLColor fill)
        {
            var cell = sheet.Range(row, startColumn, row, startColumn + span - 1).Merge().FirstCell();
            cell.Value = text;
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = fill;
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            return cell;
        }

        /// <summary>
        /// <see cref="WriteHeaderRow"/> starting at an arbitrary column and with a caller-chosen fill,
        /// for the second row of a grouped header.
        /// </summary>
        public static void WriteHeaderCells(IXLWorksheet sheet, int row, int startColumn, XLColor fill, params string[] headers)
        {
            for (var c = 0; c < headers.Length; c++)
            {
                var cell = sheet.Cell(row, startColumn + c);
                cell.Value = headers[c];
                cell.Style.Font.Bold = true;
                cell.Style.Fill.BackgroundColor = fill;
                cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            }
        }

        /// <summary>A merged label/value pair used for the stacked facts above a table.</summary>
        public static void WriteField(IXLWorksheet sheet, int row, string label, string value, int lastColumn)
        {
            var l = sheet.Cell(row, 1);
            l.Value = label;
            l.Style.Font.Bold = true;
            l.Style.Font.FontColor = MutedText;

            sheet.Range(row, 2, row, lastColumn).Merge().FirstCell().Value = value;
        }
    }
}
