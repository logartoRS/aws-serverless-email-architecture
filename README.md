# AWS Serverless Email Architecture

Arquitectura serverless para envío de correos transaccionales desacoplados usando AWS Lambda, Amazon SQS, Amazon SES y Amazon CloudWatch.

## Objetivo

Este proyecto demuestra un flujo asíncrono y resiliente para procesar solicitudes de envío de correo sin bloquear al sistema origen.

Flujo principal:

1. `EmailIngressLambda` recibe la solicitud.
2. Publica el payload en `email-jobs-queue`.
3. `EmailWorkerLambda` consume el mensaje desde SQS.
4. El worker envía el correo mediante Amazon SES.
5. Si el procesamiento falla varias veces, el mensaje se mueve a `email-jobs-dlq`.

## Arquitectura

```text
Cliente / API / POS
        |
        v
EmailIngressLambda
        |
        v
email-jobs-queue (SQS)
        |
        v
EmailWorkerLambda
        |
        v
Amazon SES
        |
        v
CloudWatch Logs

Errores repetidos
        |
        v
email-jobs-dlq (SQS DLQ)
```

Diagrama editable: `docs/architecture.drawio`

## Componentes

### 1. EmailIngressLambda
Responsabilidades:
- Recibir el request inicial.
- Validar el payload.
- Serializar el mensaje.
- Enviarlo a `email-jobs-queue`.
- Registrar logs en CloudWatch.

### 2. email-jobs-queue
Responsabilidades:
- Desacoplar productor y consumidor.
- Absorber picos de tráfico.
- Permitir reprocesamiento controlado.

### 3. EmailWorkerLambda
Responsabilidades:
- Consumir mensajes desde SQS.
- Deserializar el body.
- Construir el contenido del correo.
- Enviar el mensaje con Amazon SES.
- Registrar logs y errores.

### 4. email-jobs-dlq
Responsabilidades:
- Aislar mensajes que fallan repetidamente.
- Permitir diagnóstico manual.
- Evitar reintentos infinitos.

### 5. Amazon SES
Responsabilidades:
- Envío de correos electrónicos.
- Uso de identidad verificada.
- Sandbox para pruebas iniciales.

## Decisiones de arquitectura

### ¿Por qué SQS?
Porque desacopla la entrada del procesamiento. El productor no depende del tiempo que toma enviar el correo.

### ¿Por qué Lambda?
Porque el patrón es orientado a eventos, con bajo costo inicial y sin administrar servidores.

### ¿Por qué DLQ?
Porque los mensajes fallidos no deben perderse ni reprocesarse indefinidamente.

### ¿Por qué SES?
Porque permite un envío de correos administrado, escalable y bien integrado con AWS.

## Estructura del repositorio

```text
aws-serverless-email-architecture/
├── src/
│   ├── EmailIngressLambda/
│   │   ├── Function.cs
│   │   ├── EmailIngressLambda.csproj
│   │   └── aws-lambda-tools-defaults.json
│   └── EmailWorkerLambda/
│       ├── Function.cs
│       ├── EmailWorkerLambda.csproj
│       └── aws-lambda-tools-defaults.json
├── docs/
│   ├── architecture.drawio
│   └── architecture.png
├── scripts/
│   └── commands.md
└── README.md
```

## Requisitos

- Cuenta AWS personal
- AWS CLI configurado
- .NET 8 SDK
- Amazon.Lambda.Tools
- Correo verificado en Amazon SES
- Cola principal SQS y DLQ creadas

## Configuración previa

### 1. Instalar herramienta de Lambda
```bash
dotnet tool install -g Amazon.Lambda.Tools
```

### 2. Configurar AWS CLI
```bash
aws configure
aws sts get-caller-identity
```

### 3. Variables de entorno

#### EmailIngressLambda
- `QUEUE_URL`

#### EmailWorkerLambda
- `FROM_EMAIL`

## Dependencias

### EmailIngressLambda
```bash
dotnet add package AWSSDK.SQS
dotnet add package Amazon.Lambda.Core
dotnet add package Amazon.Lambda.Serialization.SystemTextJson
```

### EmailWorkerLambda
```bash
dotnet add package Amazon.Lambda.SQSEvents
dotnet add package AWSSDK.SimpleEmail
dotnet add package Amazon.Lambda.Core
dotnet add package Amazon.Lambda.Serialization.SystemTextJson
```

## Comandos de despliegue

### EmailIngressLambda
```bash
cd src/EmailIngressLambda
dotnet clean
dotnet restore
dotnet build -c Release
dotnet lambda deploy-function EmailIngressLambda --function-runtime dotnet8
```

### EmailWorkerLambda
```bash
cd src/EmailWorkerLambda
dotnet clean
dotnet restore
dotnet build -c Release
dotnet lambda deploy-function EmailWorkerLambda --function-runtime dotnet8
```

## Trigger de SQS para el worker

Después del despliegue:
1. Ir a AWS Lambda.
2. Abrir `EmailWorkerLambda`.
3. Agregar trigger de tipo SQS.
4. Seleccionar `email-jobs-queue`.
5. Definir batch size inicial en `1`.
6. Habilitar el trigger.

## Flujo de prueba

Payload sugerido:

```json
{
  "to": ["tu_correo_verificado@correo.com"],
  "subject": "Prueba AWS",
  "data": {
    "cliente": "Brayan",
    "monto": 99.99
  },
  "correlationId": "TEST-001"
}
```

Resultado esperado:
- Ingress Lambda recibe la solicitud.
- Publica el mensaje en SQS.
- Worker Lambda consume el mensaje.
- SES envía el correo.
- CloudWatch registra el flujo completo.

## Prueba de DLQ

Payload para forzar error:

```json
{
  "to": ["tu_correo_verificado@correo.com"],
  "subject": "FORCE_ERROR",
  "data": {
    "cliente": "Brayan",
    "monto": 10.0
  },
  "correlationId": "DLQ-TEST-001"
}
```

Configuración recomendada:
- `email-jobs-queue` con `Maximum receives = 3`
- `email-jobs-dlq` como cola de mensajes fallidos

## Permisos IAM mínimos

### EmailIngressLambdaRole
- `AWSLambdaBasicExecutionRole`
- permiso `sqs:SendMessage` sobre `email-jobs-queue`

### EmailWorkerLambdaRole
- `AWSLambdaSQSQueueExecutionRole`
- permiso `ses:SendEmail`
- logs en CloudWatch

## Mejoras futuras

- API Gateway al frente de `EmailIngressLambda`
- partial batch response
- CloudWatch alarms
- retención de logs
- IaC con AWS SAM o Terraform
- plantillas HTML versionadas
- persistencia de auditoría
- idempotencia por `correlationId`

## Capturas sugeridas para el repositorio

Agregar luego imágenes en `docs/` de:
- Lambda Ingress exitosa
- SQS con mensajes
- Lambda Worker procesando
- SES con identidad verificada
- DLQ con mensaje fallido
- CloudWatch Logs

## Notas

- En sandbox de SES solo se puede enviar a identidades verificadas.
- Si pausas el proyecto, conviene deshabilitar el trigger SQS del worker.
- La DLQ permite inspección manual de mensajes fallidos sin perder trazabilidad.
