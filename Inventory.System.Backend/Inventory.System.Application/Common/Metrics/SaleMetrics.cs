using System.Diagnostics.Metrics;

namespace Inventory.System.Application.Common.Metrics;

public static class SaleMetrics
{
    public const string MeterName = "EasySell.Sales";

    private static readonly Meter Meter = new(MeterName);
    private static readonly Counter<long> Sales = Meter.CreateCounter<long>("easysell.sales");

    // "registered" or the code of the error that rejected the sale
    public static void Record(string outcome) =>
        Sales.Add(1, new KeyValuePair<string, object?>("outcome", outcome));
}