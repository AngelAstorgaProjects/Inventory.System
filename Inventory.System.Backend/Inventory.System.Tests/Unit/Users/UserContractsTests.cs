using System.ComponentModel;
using System.Text.Json;
using System.Text.Json.Serialization;
using Inventory.System.Api.Contracts.Users;
using Inventory.System.Application.Common.Enums;
using Inventory.System.Domain.Enums;

namespace Inventory.System.Tests.Unit.Users;

// [Required], [MaxLength] and [EmailAddress] on record parameters run in MVC model binding; the integration tests cover them.
public sealed class UserContractsTests
{
    // Same settings as the API (Program.cs, ADR-021)
    private static readonly JsonSerializerOptions Api = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) }
    };

    private static string CreateBody(string roleProperty) =>
        $$"""{"username":"ana","name":"Ana","lastName":"López","email":"ana@tienda.mx","password":"Secreta123"{{roleProperty}}}""";

    [Fact]
    public void CreateUserRequest_WithRoleName_Deserializes()
    {
        var request = JsonSerializer.Deserialize<CreateUserRequest>(CreateBody(""","role":"Clerk" """), Api);

        Assert.Equal(UserRole.Clerk, request!.Role);
    }

    [Fact]
    public void CreateUserRequest_WithoutRole_FailsToDeserialize()
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<CreateUserRequest>(CreateBody(""), Api));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("\"Owner\"")]
    public void CreateUserRequest_WithNumericOrUnknownRole_FailsToDeserialize(string role)
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<CreateUserRequest>(CreateBody(",\"role\":" + role), Api));
    }

    [Fact]
    public void UpdateUserRequest_WithoutPassword_DeserializesWithNullPassword()
    {
        var request = JsonSerializer.Deserialize<UpdateUserRequest>(
            """{"username":"ana","name":"Ana","lastName":"López","email":"ana@tienda.mx","role":"Administrator"}""", Api);

        Assert.Null(request!.Password);
    }

    [Fact]
    public void SetUserStatusRequest_WithoutIsActive_FailsToDeserialize()
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<SetUserStatusRequest>("{}", Api));
    }

    [Fact]
    public void CreateUserRequest_ToCommand_CopiesEveryField()
    {
        var command = new CreateUserRequest("ana", "Ana", "López", "ana@tienda.mx", UserRole.Clerk, "Secreta123").ToCommand();

        Assert.Equal(("ana", "Ana", "López", "ana@tienda.mx", UserRole.Clerk, "Secreta123"),
            (command.Username, command.Name, command.LastName, command.Email, command.Role, command.Password));
    }

    [Fact]
    public void UpdateUserRequest_ToCommand_KeepsNullPassword()
    {
        var command = new UpdateUserRequest("ana", "Ana", "López", "ana@tienda.mx", UserRole.Clerk).ToCommand();

        Assert.Null(command.Password);
    }

    [Fact]
    public void GetUsersQuery_ToFilters_CopiesEveryField()
    {
        var filters = new GetUsersQuery(2, 20, "ana", UserRole.Clerk, false, UserOrderBy.Email, ListSortDirection.Descending).ToFilters();

        Assert.Equal(2, filters.Page);
        Assert.Equal(20, filters.PageSize);
        Assert.Equal("ana", filters.Search);
        Assert.Equal(UserRole.Clerk, filters.Role);
        Assert.False(filters.IsActive);
        Assert.Equal(UserOrderBy.Email, filters.OrderBy);
        Assert.Equal(ListSortDirection.Descending, filters.OrderDirection);
    }
}
