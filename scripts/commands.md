# Comandos útiles

## AWS CLI
```bash
aws configure
aws sts get-caller-identity
```

## Lambda Tools
```bash
dotnet tool install -g Amazon.Lambda.Tools
dotnet lambda --help
```

## Despliegue Ingress
```bash
cd src/EmailIngressLambda
dotnet clean
dotnet restore
dotnet build -c Release
dotnet lambda deploy-function EmailIngressLambda --function-runtime dotnet8
```

## Despliegue Worker
```bash
cd src/EmailWorkerLambda
dotnet clean
dotnet restore
dotnet build -c Release
dotnet lambda deploy-function EmailWorkerLambda --function-runtime dotnet8
```

## GitHub
```bash
git init
git add .
git commit -m "feat: initial serverless email architecture"
git remote add origin https://github.com/TU_USUARIO/aws-serverless-email-architecture.git
git branch -M main
git push -u origin main
```
