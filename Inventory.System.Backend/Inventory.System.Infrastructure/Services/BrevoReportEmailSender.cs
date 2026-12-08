using System.Net.Http.Json;
using Inventory.System.Application.Common.Models.ReportModels;
using Inventory.System.Application.Interfaces.Reports;
using Inventory.System.Infrastructure.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Inventory.System.Infrastructure.Services;

public class BrevoReportEmailSender : IReportEmailSender
{
    private const string Url = "https://api.brevo.com/v3/smtp/email";

    private readonly HttpClient _httpClient;
    private readonly BrevoOptions _options;
    private readonly ILogger<BrevoReportEmailSender> _logger;

    public BrevoReportEmailSender(HttpClient httpClient, IOptions<BrevoOptions> options, ILogger<BrevoReportEmailSender> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;
    }

    public async Task SendAsync(ReportEmail email)
    {
        if (!_options.IsConfigured)
        {
            throw new ReportException("El envío de correo no está configurado.");
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, Url)
        {
            Content = JsonContent.Create(new
            {
                sender = new { email = _options.SenderEmail, name = _options.SenderName },
                to = email.Recipients.Select(recipient => new { email = recipient }),
                subject = email.Subject,
                textContent = email.Body,
                // byte[] is written as base64, as Brevo expects
                attachment = new[] { new { name = email.FileName, content = email.Content } }
            })
        };
        request.Headers.Add("api-key", _options.ApiKey);

        try
        {
            using var response = await _httpClient.SendAsync(request);
            if (response.IsSuccessStatusCode)
            {
                return;
            }

            // Only the status: the body can repeat the addresses
            _logger.LogWarning("Brevo rejected the report email with status {StatusCode}", (int)response.StatusCode);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(ex, "Brevo did not answer");
        }

        throw new ReportException("No se pudo enviar el correo.");
    }
}
