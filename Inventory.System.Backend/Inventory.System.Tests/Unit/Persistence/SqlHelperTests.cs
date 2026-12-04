using Inventory.System.Infrastructure.Persistence.Helpers;

namespace Inventory.System.Tests.Unit.Persistence;

public sealed class SqlHelperTests
{
    [Theory]
    [InlineData(null, null)]
    [InlineData("   ", null)]
    [InlineData(" coca ", "coca")]
    [InlineData("50%", @"50\%")]
    [InlineData("a_b", @"a\_b")]
    [InlineData(@"a\b", @"a\\b")]
    public void EscapeLike_EscapesWildcardsAndSkipsBlank(string? search, string? expected)
    {
        Assert.Equal(expected, SqlHelper.EscapeLike(search));
    }
}
