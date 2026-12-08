using Inventory.System.Application.Common.Models.SaleModels;

namespace Inventory.System.Application.Interfaces.Services;

// Passes the barcodes scanned on the phone to the computer of the same user. Nothing is stored.
public interface IScanRelay
{
    // openedAt is when the screen opened, not this connection: a screen that connects again keeps its place
    ScanListener Listen(int userId, long openedAt);

    // False when the user has no computer listening
    bool Publish(int userId, string barcode);
}
