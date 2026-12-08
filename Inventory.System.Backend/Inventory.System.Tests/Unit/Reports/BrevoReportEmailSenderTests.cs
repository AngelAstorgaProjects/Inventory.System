using System.Net;
using System.Text.Json;
using Inventory.System.Application.Common.Models.ReportModels;
using Inventory.System.Application.Interfaces.Reports;
using Inventory.System.Infrastructure.Options;
using Inventory.System.Infrastructure.Services;
using Microsoft.Extensions.Logging.Abstractions;

namespace Inventory.System.Tests.Unit.Reports;

public sealed class BrevoReportEmailSenderTests
{
    private static readonly ReportEmail Email = new(["ana@example.com", "luis@example.com"], "Asunto", "Cuerpo", "reporte.xlsx", [1, 2, 3]);

    private readonly List<(HttpRequestMessage Request, string Body)> _requests = [];

    private BrevoReportEmailSender Sender(Func<HttpStatusCode> answer, bool configured = true)
    {
        var options = configured
            ? new BrevoOptions { ApiKey = "the-key", SenderEmail = "tienda@example.com", SenderName = "EasySell" }
            : new BrevoOptions();
        return new BrevoReportEmailSender(new HttpClient(new Handler(_requests, answer)),
            Microsoft.Extensions.Options.Options.Create(options), NullLogger<BrevoReportEmailSender>.Instance);
    }

    [Fact]
    public async Task Send_PostsTheEmailWithItsAttachment()
    {
        await Sender(() => HttpStatusCode.Created).SendAsync(Email);

        var (request, body) = Assert.Single(_requests);
        Assert.Equal((HttpMethod.Post, "https://api.brevo.com/v3/smtp/email"), (request.Method, request.RequestUri!.ToString()));
        Assert.Equal("the-key", Assert.Single(request.Headers.GetValues("api-key")));

        var json = JsonDocument.Parse(body).RootElement;
        Assert.Equal("tienda@example.com", json.GetProperty("sender").GetProperty("email").GetString());
        Assert.Equal("EasySell", json.GetProperty("sender").GetProperty("name").GetString());
        Assert.Equal(Email.Recipients, json.GetProperty("to").EnumerateArray().Select(to => to.GetProperty("email").GetString()));
        Assert.Equal("Asunto", json.GetProperty("subject").GetString());
        Assert.Equal("Cuerpo", json.GetProperty("textContent").GetString());
        var attachment = Assert.Single(json.GetProperty("attachment").EnumerateArray());
        Assert.Equal("reporte.xlsx", attachment.GetProperty("name").GetString());
        Assert.Equal(Email.Content, attachment.GetProperty("content").GetBytesFromBase64());
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task Send_WhenBrevoRejectsIt_ThrowsASafeMessage(HttpStatusCode status)
    {
        var error = await Assert.ThrowsAsync<ReportException>(() => Sender(() => status).SendAsync(Email));

        Assert.Equal("No se pudo enviar el correo.", error.Message);
    }

    [Fact]
    public async Task Send_WhenBrevoDoesNotAnswer_ThrowsASafeMessage()
    {
        Func<HttpStatusCode>[] failures = [() => throw new TaskCanceledException(), () => throw new HttpRequestException("no route")];

        foreach (var failure in failures)
        {
            var error = await Assert.ThrowsAsync<ReportException>(() => Sender(failure).SendAsync(Email));
            Assert.Equal("No se pudo enviar el correo.", error.Message);
        }
    }

    [Fact]
    public async Task Send_WithoutConfiguration_ThrowsAndCallsNothing()
    {
        var error = await Assert.ThrowsAsync<ReportException>(() => Sender(() => HttpStatusCode.Created, configured: false).SendAsync(Email));

        Assert.Equal("El envío de correo no está configurado.", error.Message);
        Assert.Empty(_requests);
    }

    private sealed class Handler(List<(HttpRequestMessage, string)> requests, Func<HttpStatusCode> answer) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            requests.Add((request, await request.Content!.ReadAsStringAsync(cancellationToken)));
            return new HttpResponseMessage(answer());
        }
    }
}
