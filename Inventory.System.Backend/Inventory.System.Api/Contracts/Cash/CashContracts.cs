using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Inventory.System.Application.Common.Enums;
using Inventory.System.Application.Common.Models.CashModels;
using Inventory.System.Domain.Entities;

namespace Inventory.System.Api.Contracts.Cash;

// From is inclusive and To exclusive on the opening date, as in GetStockMovementsQuery
public record GetCashShiftsQuery(
    [Range(1, int.MaxValue)] int Page = 1,
    [Range(1, 100)] int PageSize = 10,
    [EnumDataType(typeof(CashShiftStatus))] CashShiftStatus? Status = null,
    DateTimeOffset? From = null,
    DateTimeOffset? To = null,
    CashShiftOrderBy? OrderBy = null,
    ListSortDirection? OrderDirection = null) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (From > To)
        {
            yield return new ValidationResult("La fecha inicial no puede ser posterior a la final.", [nameof(From), nameof(To)]);
        }
    }

    public CashShiftPaginationFilters ToFilters() => new()
    {
        Page = Page,
        PageSize = PageSize,
        Status = Status,
        From = From,
        To = To,
        OrderBy = OrderBy,
        OrderDirection = OrderDirection
    };
}

public record OpenCashShiftRequest([property: JsonRequired] decimal OpeningBalance) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) =>
        CashAmount.Validate(OpeningBalance, nameof(OpeningBalance), "El fondo inicial");

    public OpenCashShiftCommand ToCommand() => new(OpeningBalance);
}

public record CloseCashShiftRequest([property: JsonRequired] decimal CountedCash) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) =>
        CashAmount.Validate(CountedCash, nameof(CountedCash), "El efectivo contado");

    public CloseCashShiftCommand ToCommand(Guid cashShiftId) => new(cashShiftId, CountedCash);
}

// A cut is of one shift or of a period of sale dates (From inclusive, To exclusive), never both
public record GetCashCutQuery(Guid? ShiftId = null, DateTimeOffset? From = null, DateTimeOffset? To = null) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var byPeriod = From is not null || To is not null;
        if (ShiftId is null == !byPeriod)
        {
            yield return new ValidationResult("Elige un turno o un periodo, no ambos.", [nameof(ShiftId), nameof(From), nameof(To)]);
            yield break;
        }

        if (byPeriod && (From is null || To is null))
        {
            yield return new ValidationResult("El periodo necesita fecha inicial y final.", [nameof(From), nameof(To)]);
        }
        else if (From > To)
        {
            yield return new ValidationResult("La fecha inicial no puede ser posterior a la final.", [nameof(From), nameof(To)]);
        }
    }

    public CashCutFilters ToFilters() => new(ShiftId, From, To);
}

public record CreatedCashShiftResponse(Guid Id);

internal static class CashAmount
{
    // Same rules as CashShift: from 0 to AmountMax, at most two decimals
    public static IEnumerable<ValidationResult> Validate(decimal amount, string member, string label)
    {
        if (amount < 0 || amount > CashShift.AmountMax)
        {
            yield return new ValidationResult($"{label} debe estar entre 0 y {CashShift.AmountMax:N2}.", [member]);
        }

        if (decimal.Round(amount, 2) != amount)
        {
            yield return new ValidationResult($"{label} admite como máximo dos decimales.", [member]);
        }
    }
}
