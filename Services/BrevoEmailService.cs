using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Ex_labs.Services;

public sealed class BrevoEmailService
{
    private const string BrevoEndpoint = "https://api.brevo.com/v3/smtp/email";
    private const string DefaultApiKey = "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";
    private const string DefaultSenderEmail = "polancojulio473@gmail.com";
    private const string DefaultSenderName = "EX-Labs";

    private readonly string _apiKey;
    private readonly string _senderEmail;
    private readonly string _senderName;
    private static readonly HttpClient _httpClient = new();

    public string? LastError { get; private set; }

    public BrevoEmailService(
        string? apiKey = null,
        string? senderEmail = null,
        string? senderName = null)
    {
        _apiKey = string.IsNullOrWhiteSpace(apiKey) ? DefaultApiKey : apiKey.Trim();
        _senderEmail = string.IsNullOrWhiteSpace(senderEmail) ? DefaultSenderEmail : senderEmail.Trim();
        _senderName = string.IsNullOrWhiteSpace(senderName) ? DefaultSenderName : senderName.Trim();
    }

    public async Task<bool> SendAppointmentConfirmationAsync(
        string? recipientEmail,
        string patientName,
        string studyName,
        string doctorName,
        string appointmentDateText,
        string timeSlotLabel,
        int orderNumber)
    {
        LastError = null;

        if (string.IsNullOrWhiteSpace(recipientEmail))
        {
            LastError = "El paciente no tiene correo electrónico registrado.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(_apiKey) || _apiKey == "TU_NUEVA_API_KEY_DE_BREVO")
        {
            LastError = "Configura una API key válida de Brevo en BrevoEmailService.";
            return false;
        }

        try
        {
            var payload = new
            {
                sender = new
                {
                    name = _senderName,
                    email = _senderEmail
                },
                to = new[]
                {
                    new
                    {
                        email = recipientEmail.Trim(),
                        name = patientName
                    }
                },
                subject = $"Confirmación de cita #{orderNumber} - {studyName}",
                htmlContent = $@"
                    <div style='font-family: Arial, sans-serif; color: #1F2937; max-width: 520px; margin: 0 auto;'>
                        <div style='background: linear-gradient(90deg, #0098C9, #24C6F0); padding: 16px 20px; border-radius: 10px 10px 0 0;'>
                            <h2 style='margin: 0; color: #FFFFFF; font-size: 20px;'>Cita Agendada con Éxito</h2>
                        </div>
                        <div style='border: 1px solid #E5E7EB; border-top: none; padding: 20px; border-radius: 0 0 10px 10px;'>
                            <p>Hola <strong>{System.Net.WebUtility.HtmlEncode(patientName)}</strong>,</p>
                            <p>Tu cita se ha registrado correctamente en el sistema. Aquí tienes los detalles:</p>
                            <ul style='line-height: 1.7; padding-left: 18px;'>
                                <li><strong>Folio / Orden:</strong> #{orderNumber}</li>
                                <li><strong>Estudio / Tipo de cita:</strong> {System.Net.WebUtility.HtmlEncode(studyName)}</li>
                                <li><strong>Médico asignado:</strong> {System.Net.WebUtility.HtmlEncode(doctorName)}</li>
                                <li><strong>Fecha:</strong> {System.Net.WebUtility.HtmlEncode(appointmentDateText)}</li>
                                <li><strong>Horario:</strong> {System.Net.WebUtility.HtmlEncode(timeSlotLabel)}</li>
                            </ul>
                            <p style='margin-top: 18px; font-size: 13px; color: #6B7280;'>Si necesitas realizar algún cambio, comunícate con la clínica.</p>
                        </div>
                    </div>"
            };

            string json = JsonSerializer.Serialize(payload);
            using var request = new HttpRequestMessage(HttpMethod.Post, BrevoEndpoint);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            request.Headers.TryAddWithoutValidation("api-key", _apiKey);
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");

            using HttpResponseMessage response = await _httpClient.SendAsync(request);
            if (!response.IsSuccessStatusCode)
            {
                string body = await response.Content.ReadAsStringAsync();
                LastError = $"HTTP {(int)response.StatusCode}: {body}";
                return false;
            }

            return true;
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
            return false;
        }
    }
}