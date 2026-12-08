using System.Threading.Channels;

namespace Inventory.System.Application.Common.Models.SaleModels;

// Gets barcodes until it is disposed
public sealed class ScanListener(ChannelReader<string> barcodes, Action close) : IDisposable
{
    public ChannelReader<string> Barcodes { get; } = barcodes;

    public void Dispose() => close();
}
