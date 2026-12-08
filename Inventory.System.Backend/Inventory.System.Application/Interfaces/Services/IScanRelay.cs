using Inventory.System.Application.Common.Models.SaleModels;

namespace Inventory.System.Application.Interfaces.Services;

// Passes the barcodes scanned on the phone to the computer of the same user. Nothing is stored.
public interface IScanRelay
{
    ScanListener Listen(int userId);

    // False when the user has no computer listening
    bool Publish(int userId, string barcode);
}
