using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;
using Inventory.System.Api.Contracts.Cash;

namespace Inventory.System.Tests.Unit.Cash;

// Attributes on record parameters run in MVC model binding; the integration tests cover them.
public sealed class CashContractsTests
{
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) }
    };

    private static List<ValidationResult> Errors(IValidatableObject request) =>
        request.Validate(new ValidationContext(request)).ToList();

    [Fact]
    public void OpenCashShiftRequest_WithoutTheBalance_FailsToDeserialize()
    {
        // An empty field is not $0.00
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<OpenCashShiftRequest>("{}", Web));
    }

    [Fact]
    public void CloseCashShiftRequest_WithoutTheCountedCash_FailsToDeserialize()
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<CloseCashShiftRequest>("{}", Web));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(99_999_999.99)]
    public void OpenCashShiftRequest_WithAValidBalance_HasNoErrors(decimal balance)
    {
        Assert.Empty(Errors(new OpenCashShiftRequest(balance)));
    }

    [Theory]
    [InlineData(-0.01)]
    [InlineData(100_000_000)]
    [InlineData(1.005)]
    public void AmountRequests_OutOfRangeOrWithThreeDecimals_ReturnAnError(decimal amount)
    {
        Assert.Single(Errors(new OpenCashShiftRequest(amount)));
        Assert.Single(Errors(new CloseCashShiftRequest(amount)));
    }

    [Fact]
    public void GetCashCutQuery_OfAShift_HasNoErrors()
    {
        Assert.Empty(Errors(new GetCashCutQuery(ShiftId: Guid.NewGuid())));
    }

    [Fact]
    public void GetCashCutQuery_OfAPeriod_HasNoErrors()
    {
        Assert.Empty(Errors(new GetCashCutQuery(From: DateTimeOffset.UtcNow.AddDays(-1), To: DateTimeOffset.UtcNow)));
    }

    public static TheoryData<GetCashCutQuery> InvalidCuts => new()
    {
        new GetCashCutQuery(),
        new GetCashCutQuery(Guid.NewGuid(), DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow),
        new GetCashCutQuery(From: DateTimeOffset.UtcNow),
        new GetCashCutQuery(To: DateTimeOffset.UtcNow),
        new GetCashCutQuery(From: DateTimeOffset.UtcNow, To: DateTimeOffset.UtcNow.AddDays(-1))
    };

    [Theory]
    [MemberData(nameof(InvalidCuts))]
    public void GetCashCutQuery_WithoutExactlyAShiftOrAFullPeriod_ReturnsAnError(GetCashCutQuery query)
    {
        Assert.Single(Errors(query));
    }

    [Fact]
    public void GetCashShiftsQuery_WithFromAfterTo_ReturnsAnError()
    {
        Assert.Single(Errors(new GetCashShiftsQuery(From: DateTimeOffset.UtcNow, To: DateTimeOffset.UtcNow.AddDays(-1))));
    }
}
