using System.Text;
using System.Text.Json.Serialization;
using Inventory.System.Api.Middleware;
using Inventory.System.Api.Options;
using Inventory.System.Api.Extensions;
using Inventory.System.Api.Streaming;
using Inventory.System.Application;
using Inventory.System.Infrastructure;
using Inventory.System.Infrastructure.Options;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.AddObservability();

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
// Enums travel by name (e.g. "Administrator"), as the frontend types expect; numbers are rejected.
builder.Services.AddControllers().AddJsonOptions(options =>
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

var allowedOrigins = builder.Configuration.GetSection("Auth:AllowedOrigins").Get<string[]>() ?? [];

// Refresh token cookie (ADR-001, ADR-007) and its CSRF check (ADR-008).
builder.Services.Configure<RefreshCookieOptions>(options =>
{
    options.Name = "refresh_token";
    options.CsrfHeaderName = "X-CSRF-Protection";
    options.AllowedOrigins = allowedOrigins;
    options.Cookie = new CookieOptions
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = "/api/auth"
    };
});

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<JwtOptions>>((options, jwtOptions) =>
    {
        var jwt = jwtOptions.Value;
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = "sub",
            RoleClaimType = "role"
        };
    });
builder.Services.AddRateLimiterExtension();

builder.Services.AddOptions<ReportRunOptions>()
    .Bind(builder.Configuration.GetSection(ReportRunOptions.SectionName))
    .Validate(o => o.RunKey.Length is 0 or >= ReportRunOptions.MinKeyLength, "Reports:RunKey must be empty or have at least 32 characters.")
    .ValidateOnStart();

// ADR-006: CORS only in development; production serves frontend and API from one origin (ADR-005).
// The exception is listening to scans, for hosts whose proxy holds the events (ADR-029).
builder.Services.AddCors(options =>
{
    options.AddPolicy(ScanStream.CorsPolicy, policy => policy
        .WithOrigins(allowedOrigins)
        .WithMethods("GET")
        .WithHeaders("Authorization"));

    if (builder.Environment.IsDevelopment())
    {
        options.AddDefaultPolicy(policy => policy
            .WithOrigins(allowedOrigins)
            .WithMethods("GET", "POST", "PUT", "PATCH", "DELETE")
            .WithHeaders("Content-Type", "Authorization", "X-CSRF-Protection")
            .AllowCredentials());
    }
});

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
var app = builder.Build();

app.UseExceptionHandler();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseCors();
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

app.MapControllers();

app.Run();
