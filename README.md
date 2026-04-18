# RabbitMQ Publisher & Consumer — Microservices Study

> [Leia em Português](#documentação-em-português)

## Overview

A portfolio project demonstrating asynchronous messaging between two .NET 10 microservices using RabbitMQ as the message broker. Built with production-grade patterns including dead-letter exchanges (DLX), retry queues with TTL, and a final dead-letter queue (DLQ).

## Architecture

```
                                     ┌──────────────────────────────────────────────────────┐
                                     │                    RabbitMQ Broker                   │
                                     │                                                      │
HTTP Client                          │  messages.exchange ──► messages.queue ──► Consumer   │
    │                                │        ▲                    │ (on failure)           │
    │  POST /api/messages            │        │                    ▼                        │
    └──────────────► Publisher ──────┤        │          messages.dlx.exchange              │
                     (:5200)         │        │              │           │                  │
                                     │        │              ▼           ▼                  │
                                     │  messages.retry.5s   messages.dlq                    │
                                     │  (TTL 5s → re-route)  (final parking)                │
                                     └──────────────────────────────────────────────────────┘
```

### Components

| Component | Role | Port |
|-----------|------|------|
| Publisher | Minimal API that receives HTTP requests and publishes messages to RabbitMQ via the Advanced API | 5200 |
| Consumer | Minimal API with a `BackgroundService` that listens to the queue, processes messages, and exposes them via GET | 5100 |
| RabbitMQ | AMQP 0-9-1 message broker with management plugin | 5672 (AMQP) / 15672 (UI) |

### Message Flow

1. Client sends `POST /api/messages` with a JSON body `{ "content": "..." }` to the Publisher.
2. Publisher serializes a `MessageEvent` (content + ISO 8601 timestamp) and publishes it to `messages.exchange` (direct) with routing key `messages.key` and `DeliveryMode = 2` (persistent).
3. RabbitMQ routes the message to `messages.queue` (bound with `messages.key`).
4. Consumer's `BackgroundService` picks up the message, deserializes it, formats it as `[HH:mm:ss] content`, stores it in an in-memory thread-safe list, and logs it.
5. On processing failure, the message is nacked and routed to `messages.dlx.exchange` (fanout), which fans out to both `messages.retry.5s` (TTL 5 s, then re-routed back to `messages.exchange`) and `messages.dlq` (final parking lot).

### Queue Topology

```
messages.exchange (direct, durable)
  └─ messages.queue (durable, x-dead-letter-exchange: messages.dlx.exchange)
       bound with routing key: messages.key

messages.dlx.exchange (fanout, durable)
  ├─ messages.retry.5s (durable, x-message-ttl: 5000, x-dead-letter-exchange: messages.exchange, x-dead-letter-routing-key: messages.key)
  └─ messages.dlq (durable)
```

## Tech Stack

| Technology | Version | Purpose |
|------------|---------|---------|
| .NET | 10.0 | Runtime & Minimal API framework |
| EasyNetQ | 8.1.2 | High-level .NET RabbitMQ client (Advanced API used) |
| RabbitMQ | 3.x (management image) | Message broker |
| Swashbuckle | 10.1.7 | Swagger / OpenAPI documentation |
| xUnit v3 | 3.2.2 | Unit testing framework |
| NSubstitute | 5.3.0 | Mocking library |
| Docker & Docker Compose | — | Containerization and orchestration |

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/) (for local development)
- [Docker](https://www.docker.com/) and [Docker Compose](https://docs.docker.com/compose/) (for containerized execution)

## Getting Started

### Running with Docker Compose (recommended)

```bash
docker-compose up --build
```

This starts three containers. Docker Compose waits for RabbitMQ's health check (`rabbitmq-diagnostics -q ping`) before starting Publisher and Consumer.

### Running Locally

1. Start RabbitMQ (e.g., via Docker):
   ```bash
   docker run -d --name rabbitmq -p 5672:5672 -p 15672:15672 rabbitmq:3-management
   ```

2. Run each service:
   ```bash
   dotnet run --project src/Publisher
   dotnet run --project src/Consumer
   ```
   Local URLs are defined in `launchSettings.json`:
   - Publisher: `http://localhost:5200` / `https://localhost:5201`
   - Consumer: `http://localhost:5100` / `https://localhost:5101`

### Running Tests

```bash
dotnet test
```

Tests use NSubstitute to mock `IBus` and its Advanced API. The Consumer test validates that the full DLX/Retry/DLQ topology is declared correctly (2 exchanges, 3 queues).

## API Reference

### Publisher

| Method | Endpoint | Description | Request Body | Success Response |
|--------|----------|-------------|--------------|------------------|
| POST | `/api/messages` | Publish a message to RabbitMQ | `{ "content": "string" }` | `200 OK` — `{ "message": "Message published successfully" }` |
| GET | `/health` | Health check | — | `200 OK` — `{ "status": "healthy" }` |

Error response: `503 Service Unavailable` if RabbitMQ is unreachable.

### Consumer

| Method | Endpoint | Description | Success Response |
|--------|----------|-------------|------------------|
| GET | `/messages` | List all received messages (in-memory) | `200 OK` — `["[HH:mm:ss] content", ...]` |
| GET | `/health` | Health check | `200 OK` — `{ "status": "healthy" }` |

### Swagger UI

- Publisher: [http://localhost:5200/swagger](http://localhost:5200/swagger)
- Consumer: [http://localhost:5100/swagger](http://localhost:5100/swagger)

### RabbitMQ Management UI

[http://localhost:15672](http://localhost:15672) — Default credentials: `guest` / `guest`

## Project Structure

```
├── docker-compose.yml              # Orchestrates RabbitMQ, Publisher, Consumer
├── Directory.Packages.props        # Central Package Management (NuGet versions)
├── RabbitMqStudy.sln               # Visual Studio solution
├── README.md
└── src/
    ├── Publisher/
    │   ├── Models/
    │   │   ├── MessageEvent.cs     # Event payload (Content + Timestamp)
    │   │   └── MessageRequest.cs   # Incoming HTTP request record
    │   ├── Services/
    │   │   ├── IRabbitMqService.cs  # Publish abstraction
    │   │   └── RabbitMqService.cs   # EasyNetQ Advanced API publisher
    │   ├── Program.cs              # Minimal API host, DI, endpoints
    │   ├── Dockerfile              # Multi-stage build (sdk → aspnet)
    │   └── appsettings.json
    ├── Consumer/
    │   ├── Models/
    │   │   └── MessageEvent.cs     # Deserialization target
    │   ├── Services/
    │   │   └── RabbitMqConsumerService.cs  # BackgroundService with DLX/Retry/DLQ topology
    │   ├── Program.cs              # Minimal API host, DI, endpoints
    │   ├── Dockerfile              # Multi-stage build (sdk → aspnet)
    │   └── appsettings.json
    └── Tests/
        ├── Publisher/
        │   └── RabbitMqServiceTests.cs       # Publish + serialization tests
        ├── Consumer/
        │   └── RabbitMqConsumerServiceTests.cs  # Topology declaration tests
        └── Tests.csproj
```

## Configuration

Both services read `RabbitMq:ConnectionString` from `appsettings.json` or environment variables. The Docker Compose override uses:

```
RabbitMq__ConnectionString=host=rabbitmq;port=5672;username=guest;password=guest
```

This is an EasyNetQ connection string format. Key parameters: `host`, `port`, `username`, `password`.

## Docker

Both Dockerfiles use a multi-stage build:

1. `sdk:10.0` — restore, build, publish
2. `aspnet:10.0` — runtime-only image, exposes port 5200 / 5100

The `docker-compose.yml` maps 5200:5200 (Publisher) and 5100:5100 (Consumer).

## Testing Quick Start

```bash
# Publish a message
curl -X POST http://localhost:5200/api/messages \
  -H "Content-Type: application/json" \
  -d '{"content": "Hello RabbitMQ"}'

# Check received messages
curl http://localhost:5100/messages

# Health checks
curl http://localhost:5200/health
curl http://localhost:5100/health
```

---

# Documentação em Português

## Visão Geral

Projeto de portfólio que demonstra comunicação assíncrona entre dois microsserviços .NET 10 utilizando RabbitMQ como message broker. Construído com padrões de produção incluindo dead-letter exchange (DLX), fila de retry com TTL e dead-letter queue (DLQ) final.

## Arquitetura

```
                                     ┌──────────────────────────────────────────────────────┐
                                     │                    RabbitMQ Broker                   │
                                     │                                                      │
HTTP Client                          │  messages.exchange ──► messages.queue ──► Consumer   │
    │                                │        ▲                    │ (em falha)             │
    │  POST /api/messages            │        │                    ▼                        │
    └──────────────► Publisher ──────┤        │          messages.dlx.exchange              │
                     (:5200)         │        │              │           │                  │
                                     │        │              ▼           ▼                  │
                                     │  messages.retry.5s   messages.dlq                    │
                                     │  (TTL 5s → re-rota)  (estacionamento final)          │
                                     └──────────────────────────────────────────────────────┘
```

### Componentes

| Componente | Função | Porta |
|------------|--------|-------|
| Publisher | Minimal API que recebe requisições HTTP e publica mensagens no RabbitMQ via Advanced API | 5200 |
| Consumer | Minimal API com `BackgroundService` que escuta a fila, processa mensagens e as expõe via GET | 5100 |
| RabbitMQ | Message broker AMQP 0-9-1 com plugin de gerenciamento | 5672 (AMQP) / 15672 (UI) |

### Fluxo de Mensagens

1. O cliente envia `POST /api/messages` com corpo JSON `{ "content": "..." }` para o Publisher.
2. O Publisher serializa um `MessageEvent` (conteúdo + timestamp ISO 8601) e publica no `messages.exchange` (direct) com routing key `messages.key` e `DeliveryMode = 2` (persistente).
3. O RabbitMQ roteia a mensagem para `messages.queue` (vinculada com `messages.key`).
4. O `BackgroundService` do Consumer recebe a mensagem, desserializa, formata como `[HH:mm:ss] conteúdo`, armazena em uma lista thread-safe em memória e registra no log.
5. Em caso de falha no processamento, a mensagem é rejeitada (nack) e roteada para `messages.dlx.exchange` (fanout), que distribui para `messages.retry.5s` (TTL 5s, depois re-roteada para `messages.exchange`) e `messages.dlq` (estacionamento final).

### Topologia de Filas

```
messages.exchange (direct, durável)
  └─ messages.queue (durável, x-dead-letter-exchange: messages.dlx.exchange)
       vinculada com routing key: messages.key

messages.dlx.exchange (fanout, durável)
  ├─ messages.retry.5s (durável, x-message-ttl: 5000, x-dead-letter-exchange: messages.exchange, x-dead-letter-routing-key: messages.key)
  └─ messages.dlq (durável)
```

## Stack Tecnológica

| Tecnologia | Versão | Finalidade |
|------------|--------|------------|
| .NET | 10.0 | Runtime e framework Minimal API |
| EasyNetQ | 8.1.2 | Cliente .NET de alto nível para RabbitMQ (Advanced API) |
| RabbitMQ | 3.x (imagem management) | Message broker |
| Swashbuckle | 10.1.7 | Documentação Swagger / OpenAPI |
| xUnit v3 | 3.2.2 | Framework de testes unitários |
| NSubstitute | 5.3.0 | Biblioteca de mocking |
| Docker & Docker Compose | — | Containerização e orquestração |

## Pré-requisitos

- [.NET 10 SDK](https://dotnet.microsoft.com/) (para desenvolvimento local)
- [Docker](https://www.docker.com/) e [Docker Compose](https://docs.docker.com/compose/) (para execução containerizada)

## Como Executar

### Com Docker Compose (recomendado)

```bash
docker-compose up --build
```

Isso inicia três containers. O Docker Compose aguarda o health check do RabbitMQ (`rabbitmq-diagnostics -q ping`) antes de iniciar o Publisher e o Consumer.

### Localmente

1. Inicie o RabbitMQ (ex.: via Docker):
   ```bash
   docker run -d --name rabbitmq -p 5672:5672 -p 15672:15672 rabbitmq:3-management
   ```

2. Execute cada serviço:
   ```bash
   dotnet run --project src/Publisher
   dotnet run --project src/Consumer
   ```
   URLs locais definidas em `launchSettings.json`:
   - Publisher: `http://localhost:5200` / `https://localhost:5201`
   - Consumer: `http://localhost:5100` / `https://localhost:5101`

### Executando Testes

```bash
dotnet test
```

Os testes utilizam NSubstitute para mockar `IBus` e sua Advanced API. O teste do Consumer valida que toda a topologia DLX/Retry/DLQ é declarada corretamente (2 exchanges, 3 filas).

## Referência da API

### Publisher

| Método | Endpoint | Descrição | Corpo da Requisição | Resposta de Sucesso |
|--------|----------|-----------|---------------------|---------------------|
| POST | `/api/messages` | Publica uma mensagem no RabbitMQ | `{ "content": "string" }` | `200 OK` — `{ "message": "Message published successfully" }` |
| GET | `/health` | Health check | — | `200 OK` — `{ "status": "healthy" }` |

Resposta de erro: `503 Service Unavailable` se o RabbitMQ estiver inacessível.

### Consumer

| Método | Endpoint | Descrição | Resposta de Sucesso |
|--------|----------|-----------|---------------------|
| GET | `/messages` | Lista todas as mensagens recebidas (em memória) | `200 OK` — `["[HH:mm:ss] conteúdo", ...]` |
| GET | `/health` | Health check | `200 OK` — `{ "status": "healthy" }` |

### Swagger UI

- Publisher: [http://localhost:5200/swagger](http://localhost:5200/swagger)
- Consumer: [http://localhost:5100/swagger](http://localhost:5100/swagger)

### RabbitMQ Management UI

[http://localhost:15672](http://localhost:15672) — Credenciais padrão: `guest` / `guest`

## Estrutura do Projeto

```
├── docker-compose.yml              # Orquestra RabbitMQ, Publisher, Consumer
├── Directory.Packages.props        # Gerenciamento Central de Pacotes (versões NuGet)
├── RabbitMqStudy.sln               # Solution do Visual Studio
├── README.md
└── src/
    ├── Publisher/
    │   ├── Models/
    │   │   ├── MessageEvent.cs     # Payload do evento (Content + Timestamp)
    │   │   └── MessageRequest.cs   # Record da requisição HTTP
    │   ├── Services/
    │   │   ├── IRabbitMqService.cs  # Abstração de publicação
    │   │   └── RabbitMqService.cs   # Publisher via EasyNetQ Advanced API
    │   ├── Program.cs              # Host Minimal API, DI, endpoints
    │   ├── Dockerfile              # Build multi-stage (sdk → aspnet)
    │   └── appsettings.json
    ├── Consumer/
    │   ├── Models/
    │   │   └── MessageEvent.cs     # Alvo de desserialização
    │   ├── Services/
    │   │   └── RabbitMqConsumerService.cs  # BackgroundService com topologia DLX/Retry/DLQ
    │   ├── Program.cs              # Host Minimal API, DI, endpoints
    │   ├── Dockerfile              # Build multi-stage (sdk → aspnet)
    │   └── appsettings.json
    └── Tests/
        ├── Publisher/
        │   └── RabbitMqServiceTests.cs       # Testes de publicação e serialização
        ├── Consumer/
        │   └── RabbitMqConsumerServiceTests.cs  # Testes de declaração de topologia
        └── Tests.csproj
```

## Configuração

Ambos os serviços leem `RabbitMq:ConnectionString` do `appsettings.json` ou variáveis de ambiente. O override do Docker Compose usa:

```
RabbitMq__ConnectionString=host=rabbitmq;port=5672;username=guest;password=guest
```

Este é o formato de connection string do EasyNetQ. Parâmetros principais: `host`, `port`, `username`, `password`.

## Docker

Ambos os Dockerfiles usam build multi-stage:

1. `sdk:10.0` — restore, build, publish
2. `aspnet:10.0` — imagem somente runtime, expõe porta 5200 / 5100

O `docker-compose.yml` mapeia 5200:5200 (Publisher) e 5100:5100 (Consumer).

## Teste Rápido

```bash
# Publicar uma mensagem
curl -X POST http://localhost:5200/api/messages \
  -H "Content-Type: application/json" \
  -d '{"content": "Hello RabbitMQ"}'

# Verificar mensagens recebidas
curl http://localhost:5100/messages

# Health checks
curl http://localhost:5200/health
curl http://localhost:5100/health
```

## Licença

Este projeto é apenas para fins de estudo e portfólio.
