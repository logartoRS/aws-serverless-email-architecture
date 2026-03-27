using System.Text.Json;
using Amazon.Lambda.Core;
using Amazon.SQS;
using Amazon.SQS.Model;

// Habilita JSON
[assembly: LambdaSerializer(typeof(Amazon.Lambda.Serialization.SystemTextJson.DefaultLambdaJsonSerializer))]

namespace EmailIngressLambda;

public class Function
{
    private readonly IAmazonSQS _sqsClient;

    public Function()
    {
        _sqsClient = new AmazonSQSClient();
    }

    public async Task<object> FunctionHandler(object input, ILambdaContext context)
    {
        context.Logger.LogLine("Request recibido.");

        var queueUrl = Environment.GetEnvironmentVariable("QUEUE_URL");

        if (string.IsNullOrWhiteSpace(queueUrl))
        {
            throw new Exception("La variable de entorno QUEUE_URL no está configurada.");
        }

        var payload = JsonSerializer.Serialize(input);

        context.Logger.LogLine($"Enviando mensaje a SQS. Payload: {payload}");

        var response = await _sqsClient.SendMessageAsync(new SendMessageRequest
        {
            QueueUrl = queueUrl,
            MessageBody = payload
        });

        context.Logger.LogLine($"Mensaje enviado a SQS. MessageId: {response.MessageId}");

        return new
        {
            ok = true,
            message = "Solicitud recibida y enviada a la cola",
            messageId = response.MessageId
        };
    }
}