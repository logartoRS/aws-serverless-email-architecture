using System.Text.Json;
using Amazon.Lambda.Core;
using Amazon.Lambda.SQSEvents;
using Amazon.SimpleEmail;
using Amazon.SimpleEmail.Model;

[assembly: LambdaSerializer(typeof(Amazon.Lambda.Serialization.SystemTextJson.DefaultLambdaJsonSerializer))]

namespace EmailWorkerLambda;

public class EmailRequest
{
    public List<string>? To { get; set; }
    public string? Subject { get; set; }
    public Dictionary<string, object>? Data { get; set; }
    public string? CorrelationId { get; set; }
}

public class Function
{
    private readonly IAmazonSimpleEmailService _sesClient;

    public Function()
    {
        _sesClient = new AmazonSimpleEmailServiceClient();
    }

    public async Task FunctionHandler(SQSEvent sqsEvent, ILambdaContext context)
    {
        var fromEmail = Environment.GetEnvironmentVariable("FROM_EMAIL");

        if (string.IsNullOrEmpty(fromEmail))
            throw new Exception("FROM_EMAIL no configurado");

        foreach (var record in sqsEvent.Records)
        {
            try
            {
                var email = JsonSerializer.Deserialize<EmailRequest>(record.Body,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                //if (email?.Subject == "FORCE_ERROR")
                //{
                //    throw new Exception("Error forzado para prueba de DLQ.");
                //}

                if (email?.To == null || !email.To.Any())
                    throw new Exception("No hay destinatarios");

                var html = $@"
                <html>
                    <body>
                        <h2>Correo desde AWS 🚀</h2>
                        <p>Cliente: {email.Data?["cliente"]}</p>
                        <p>Monto: {email.Data?["monto"]}</p>
                        <p>Correlation: {email.CorrelationId}</p>
                    </body>
                </html>";

                var request = new SendEmailRequest
                {
                    Source = fromEmail,
                    Destination = new Destination
                    {
                        ToAddresses = email.To
                    },
                    Message = new Message
                    {
                        Subject = new Content(email.Subject ?? "Prueba AWS"),
                        Body = new Body
                        {
                            Html = new Content(html)
                        }
                    }
                };

                var response = await _sesClient.SendEmailAsync(request);

                context.Logger.LogLine($"Correo enviado: {response.MessageId}");
            }
            catch (Exception ex)
            {
                context.Logger.LogLine($"Error: {ex}");
                throw;
            }
        }
    }
}