using ClosedXML.Excel;
using Travel.Presentation.ViewModels;

namespace Travel.Presentation.Services
{
    /// <summary>
    /// Renders the Flights report as a real .xlsx: one row per booking, with its guests stacked in one
    /// cell, then its arrival flight and its departure flight, each written on one line.
    /// </summary>
    public class FlightReportExcelExporter
    {
        public const string ContentType = ExcelFormat.ContentType;

        private const int LastColumn = 4;
        private const int HeaderRow = 1;
        private const int FirstDataRow = 2;

        /// <summary>Excel's default row height — one stacked guest name per multiple of it.</summary>
        private const double LineHeight = 15d;

        // The report's own palette. Deliberately local: no other sheet uses these, and
        // ExcelFormat.HeaderFill stays the shared grey default.
        private static readonly XLColor KeyFill = XLColor.FromHtml("#DDEBF7");
        private static readonly XLColor ArrivalFill = XLColor.FromHtml("#E2EFDA");
        private static readonly XLColor DepartureFill = XLColor.FromHtml("#FCE4D6");

        public byte[] Build(IReadOnlyList<FlightReportRow> rows)
        {
            using var workbook = new XLWorkbook();
            var sheet = workbook.Worksheets.Add("Flights");

            WriteHeader(sheet);

            var row = FirstDataRow;
            foreach (var line in rows)
            {
                var code = sheet.Cell(row, 1);
                code.Value = line.BookingCode;
                code.Style.Font.Bold = true;

                // Every guest of the booking in ONE cell, one per line.
                var name = sheet.Cell(row, 2);
                name.Value = line.PaxNames.Count == 0 ? "—" : string.Join("\n", line.PaxNames);
                name.Style.Alignment.WrapText = true;

                sheet.Cell(row, 3).Value = line.ArrivalFlight;
                sheet.Cell(row, 4).Value = line.DepartureFlight;

                sheet.Range(row, 1, row, LastColumn).Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;

                // Wrapped text is clipped to the default row height unless the height is set — Excel
                // only auto-fits a wrapped cell when the user touches the row.
                sheet.Row(row).Height = LineHeight * Math.Max(line.PaxNames.Count, 1);
                row++;
            }

            var lastRow = Math.Max(row - 1, HeaderRow);
            sheet.Range(1, 1, lastRow, LastColumn).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            sheet.Range(1, 1, lastRow, LastColumn).Style.Border.InsideBorder = XLBorderStyleValues.Thin;

            sheet.SheetView.FreezeRows(HeaderRow);
            sheet.Columns(1, LastColumn).AdjustToContents();
            // AdjustToContents ignores wrapping, so a long name would otherwise stretch column B off the page.
            sheet.Column(2).Width = 34;

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }

        private static void WriteHeader(IXLWorksheet sheet)
        {
            ExcelFormat.WriteHeaderCells(sheet, HeaderRow, 1, KeyFill, "Booking No", "Pax Names");
            ExcelFormat.WriteHeaderCells(sheet, HeaderRow, 3, ArrivalFill, "Arrival flight");
            ExcelFormat.WriteHeaderCells(sheet, HeaderRow, 4, DepartureFill, "Departure flight");
        }

        public static string FileName(DateOnly? from, DateOnly? to) => (from, to) switch
        {
            ({ } f, { } t) => $"Flights_{f:yyyy-MM-dd}_{t:yyyy-MM-dd}.xlsx",
            ({ } f, null) => $"Flights_from-{f:yyyy-MM-dd}.xlsx",
            (null, { } t) => $"Flights_until-{t:yyyy-MM-dd}.xlsx",
            _ => "Flights_All.xlsx"
        };
    }
}
