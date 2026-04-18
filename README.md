# Microservices with RabbitMQ and EasyNetQ

[🇧🇷 Versão em Português](#versão-em-português)

This project demonstrates two microservices built with .NET 10 using message-based communication with RabbitMQ and EasyNetQ.

## Project Structure

- **MessageProducer**: API that publishes order messages
- **MessageConsumer**: Service that consumes and processes messages

## Prerequisites

- .NET 10 SDK
- Docker (to run RabbitMQ)

## How to Run

### 1. Start RabbitMQ

```bash
docker-compose up -d
```

Access the management panel at: http://localhost:15672
- Username: guest
- Password: guest

### 2. Run the Consumer

```bash
cd MessageConsumer
dotnet run
```

The consumer will be running at: https://localhost:7001 (or http://localhost:5001)

### 3. Run the Producer

In another terminal:

```bash
cd MessageProducer
dotnet run
```

The producer will be running at: https://localhost:7000 (or http://localhost:5000)

### 4. Test the System

Send a POST request to create an order:

```bash
curl -X POST https://localhost:7000/api/order -H "Content-Type: application/json" -d "{\"customerName\":\"John Doe\",\"totalAmount\":150.50}"
```

Or use Swagger UI at: https://localhost:7000/swagger

You'll see logs in the Consumer console showing the received message.

## Technologies Used

- .NET 10
- EasyNetQ 7.8.0
- RabbitMQ
- ASP.NET Core Web API

## Architecture

The system uses the Pub/Sub pattern:
1. The Producer publishes `OrderMessage` messages to RabbitMQ
2. The Consumer subscribes to these messages and processes them
3. EasyNetQ automatically manages RabbitMQ queues and exchanges

---

## Versão em Português

# Microservices com RabbitMQ e EasyNetQ

Este projeto demonstra dois microservices construídos com .NET 10 usando comunicação baseada em mensagens com RabbitMQ e EasyNetQ.

## Estrutura do Projeto

- **MessageProducer**: API que publica mensagens de pedidos
- **MessageConsumer**: Serviço que consome e processa as mensagens

## Pré-requisitos

- .NET 10 SDK
- Docker (para executar o RabbitMQ)

## Como Executar

### 1. Iniciar o RabbitMQ

```bash
docker-compose up -d
```

Acesse o painel de gerenciamento em: http://localhost:15672
- Usuário: guest
- Senha: guest

### 2. Executar o Consumer

```bash
cd MessageConsumer
dotnet run
```

O consumer estará rodando em: https://localhost:7001 (ou http://localhost:5001)

### 3. Executar o Producer

Em outro terminal:

```bash
cd MessageProducer
dotnet run
```

O producer estará rodando em: https://localhost:7000 (ou http://localhost:5000)

### 4. Testar o Sistema

Envie uma requisição POST para criar um pedido:

```bash
curl -X POST https://localhost:7000/api/order -H "Content-Type: application/json" -d "{\"customerName\":\"João Silva\",\"totalAmount\":150.50}"
```

Ou use o Swagger UI em: https://localhost:7000/swagger

Você verá os logs no console do Consumer mostrando a mensagem recebida.

## Tecnologias Utilizadas

- .NET 10
- EasyNetQ 7.8.0
- RabbitMQ
- ASP.NET Core Web API

## Arquitetura

O sistema usa o padrão Pub/Sub:
1. O Producer publica mensagens do tipo `OrderMessage` no RabbitMQ
2. O Consumer se inscreve nessas mensagens e as processa
3. O EasyNetQ gerencia automaticamente as filas e exchanges do RabbitMQ
