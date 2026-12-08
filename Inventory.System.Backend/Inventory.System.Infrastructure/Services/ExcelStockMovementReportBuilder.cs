using ClosedXML.Excel;
using Inventory.System.Application.Common.Models.InventoryModels;
using Inventory.System.Application.Interfaces.Reports;
using Inventory.System.Domain.Enums;

namespace Inventory.System.Infrastructure.Services;

public class ExcelStockMovementReportBuilder : IStockMovementReportBuilder
{
    private const int HeaderRow = 7;
    private const string MoneyFormat = "$#,##0.00";

    // Fixed widths: measuring the content of every row is slow in a large file
    private static readonly (string Title, double Width)[] Columns =
    [
        ("Fecha", 18), ("Producto", 35), ("Código de barras", 20), ("Tipo", 12), ("Cantidad", 11),
        ("Existencias antes", 18), ("Existencias después", 20), ("Motivo", 40), ("Usuario", 28),
        ("Folio de venta", 17), ("Precio unitario", 16), ("Importe", 16)
    ];

    public byte[] Build(StockMovementReportFilters filters, string generatedBy, IReadOnlyList<StockMovementReportRow> rows)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Movimientos");

        for (var i = 0; i < Columns.Length; i++)
        {
            sheet.Column(i + 1).Width = Columns[i].Width;
            sheet.Cell(HeaderRow, i + 1).Value = Columns[i].Title;
        }
        sheet.Range(HeaderRow, 1, HeaderRow, Columns.Length).Style.Font.Bold = true;

        sheet.Cell(1, 1).Value = "Reporte de movimientos";
        sheet.Cell(1, 1).Style.Font.Bold = true;
        // To is exclusive: the last day of the period is the one that ends there
        WriteInfo(sheet, 2, "Periodo", $"{LocalDay(filters.From)} a {LocalDay(filters.To.AddTicks(-1))}");
        WriteInfo(sheet, 3, "Tipo", filters.Type is { } type ? TypeLabel(type) : "Todos");
        WriteInfo(sheet, 4, "Búsqueda", string.IsNullOrWhiteSpace(filters.Search) ? "Sin búsqueda" : filters.Search);
        WriteInfo(sheet, 5, "Generado por", generatedBy);

        // Setting Value stores text as text, never as a formula, whatever a product name or a reason starts with
        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            var number = HeaderRow + 1 + i;
            sheet.Cell(number, 1).Value = TimeZoneInfo.ConvertTime(row.CreatedAt, filters.TimeZone).DateTime;
            sheet.Cell(number, 2).Value = row.ProductName;
            sheet.Cell(number, 3).Value = row.Barcode;
            sheet.Cell(number, 4).Value = TypeLabel(row.Type);
            sheet.Cell(number, 5).Value = row.Quantity;
            sheet.Cell(number, 6).Value = row.PreviousStock;
            sheet.Cell(number, 7).Value = row.NewStock;
            sheet.Cell(number, 8).Value = row.Reason;
            sheet.Cell(number, 9).Value = row.UserFullName;
            sheet.Cell(number, 10).Value = row.SaleNumber;
            sheet.Cell(number, 11).Value = row.UnitPrice;
            sheet.Cell(number, 12).Value = row.Amount;
        }

        if (rows.Count > 0)
        {
            var lastRow = HeaderRow + rows.Count;
            sheet.Range(HeaderRow + 1, 1, lastRow, 1).Style.DateFormat.Format = "dd/mm/yyyy hh:mm";
            sheet.Range(HeaderRow + 1, 11, lastRow, 12).Style.NumberFormat.Format = MoneyFormat;
        }
        sheet.Range(HeaderRow, 1, HeaderRow + rows.Count, Columns.Length).SetAutoFilter();
        sheet.SheetView.FreezeRows(HeaderRow);

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();

        string LocalDay(DateTimeOffset date) => TimeZoneInfo.ConvertTime(date, filters.TimeZone).ToString("dd'/'MM'/'yyyy");
    }

    private static void WriteInfo(IXLWorksheet sheet, int row, string label, string value)
    {
        sheet.Cell(row, 1).Value = label;
        sheet.Cell(row, 1).Style.Font.Bold = true;
        sheet.Cell(row, 2).Value = value;
    }

    // Same labels as movement.labels.ts in the frontend
    private static string TypeLabel(StockMovementType type) => type switch
    {
        StockMovementType.Entry => "Entrada",
        StockMovementType.Adjustment => "Ajuste",
        StockMovementType.Sale => "Venta",
        StockMovementType.Resolution => "Resolución",
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "The movement type has no label.")
    };
}
