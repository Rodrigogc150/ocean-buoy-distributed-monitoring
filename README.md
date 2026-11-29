# Ocean Buoy Distributed Monitoring: a real-time IoT sensor pipeline

A distributed system that **collects, aggregates, processes, stores and visualises** sensor data from simulated ocean buoys (**WAVY**) in real time. Its components are independent services that communicate through **RabbitMQ (publish/subscribe)**, **gRPC** and **TCP sockets**, with a shared **SQLite** store and an **ASP.NET MVC** web interface.

## Architecture

```mermaid
flowchart LR
    subgraph Sensors["WAVY buoys (IoT clients)"]
        W1["WAVY C#<br/>(N simulated buoys)"]
        W2["WAVY Python<br/>(pika)"]
    end

    MQ[("RabbitMQ<br/>topic exchange<br/>sensor_data")]
    AG["Aggregator<br/>batches per buoy"]
    PP["PreProcessorService<br/>gRPC server<br/>AVG / MAX / MIN"]
    SV["TCP Server<br/>:5000"]
    DB[("SQLite<br/>Registos + Analises")]
    WEB["Web UI<br/>ASP.NET MVC"]

    W1 -- "publish sensor.*" --> MQ
    W2 -- "publish sensor.*" --> MQ
    MQ -- subscribe --> AG
    AG -- "gRPC: batch" --> PP
    PP -- "statistics" --> DB
    AG -- "TCP: processed data" --> SV
    SV --> DB
    DB --> WEB
    WEB -- "gRPC: request analysis<br/>for a time window" --> PP
```

| Component | Role | Technology |
|---|---|---|
| **WAVY (C#)** | Simulates N buoys in parallel threads, each publishing accelerometer and gyroscope readings | .NET 8, RabbitMQ.Client |
| **WAVY (Python)** | A second publisher in another language, which shows **interoperability** | Python, pika |
| **RabbitMQ** | Asynchronous, decoupled messaging through a *topic* exchange (`sensor.<type>`) | RabbitMQ |
| **Aggregator** | Subscribes to topics and accumulates readings in **configurable batches per buoy** (`agregador_config.csv`). Sends each batch for processing via gRPC, then forwards the results to the server | RabbitMQ consumer, gRPC client, TCP client |
| **PreProcessorService** | Remote computation service that returns mean, max and min. It includes an extension point for offloading heavier analyses to HPC | gRPC server (ASP.NET Core) |
| **TCP Server** | Receives processed data and persists it to SQLite and a log file, with thread-safe writes | TCP sockets, SQLite |
| **Web UI** | Lets users query readings with filters, view charts and **request new analyses** for any buoy, sensor and time window | ASP.NET MVC, gRPC client |

**Message format**

```
WAVY001|Acelerometro|6.52|2025-06-09T18:27:49Z
<buoy id>|<sensor type>|<value>|<UTC timestamp>
```

## Distributed-systems concepts in practice

- **Asynchronous, decoupled communication:** publishers never know who consumes their data.
- **Topic-based routing:** consumers subscribe only to the sensor types they need.
- **Remote procedure calls (gRPC)** with strongly typed `.proto` contracts.
- **Heterogeneous clients:** C# and Python publishers share the same protocol.
- **Shared persistence** with concurrency control.
- **Modularity:** each service can be scaled, replaced or evolved on its own.

## How to run

**Requirements:** .NET 8 SDK, Docker, and Python 3 for the optional Python buoy.

```bash
# 1. Message broker
docker compose up -d

# 2. Services (one terminal each, in this order)
dotnet run --project src/PreProcessorService      # gRPC on http://localhost:5280
dotnet run --project src/Servidor                 # TCP on port 5000
dotnet run --project src/Agregador
dotnet run --project src/VisualizacaoWeb          # web UI on http://localhost:5033

# 3. Start the buoys
dotnet run --project src/Wavy -- 127.0.0.1 --multi5 --msgs10   # 5 buoys, 10 readings each
pip install pika && python src/wavy-python/wavy_python.py      # optional: Python buoy (WAVY999)
```

You can also open `OceanMonitoring.sln` in Visual Studio and start several projects at once.

**Configuration**

| Variable | Default | Purpose |
|---|---|---|
| `OCEAN_DB_PATH` | `<temp>/ocean-monitoring/dados_nova.sqlite` | Shared SQLite database file |
| `RABBITMQ_HOST` / `RABBITMQ_USER` / `RABBITMQ_PASSWORD` | `localhost` / `guest` / `guest` | Broker connection used by the C# buoys |

Per-buoy batching and the target server are set in `src/Agregador/agregador_config.csv`.

## Repository structure

```
├── src/
│   ├── Wavy/                  # C# buoy simulator (publisher)
│   ├── wavy-python/           # Python buoy (publisher)
│   ├── Agregador/             # aggregator (subscriber + gRPC client + TCP client)
│   ├── PreProcessorService/   # gRPC statistics service
│   ├── Servidor/              # TCP server + persistence
│   └── VisualizacaoWeb/       # ASP.NET MVC dashboard
├── docs/report_pt.pdf         # project report (Portuguese)
├── docker-compose.yml         # RabbitMQ
└── OceanMonitoring.sln
```

## Tech stack

C# · .NET 8 · ASP.NET Core MVC · gRPC / Protocol Buffers · RabbitMQ · TCP sockets · SQLite · Python · Docker

## Context

Final project (TP2) for *Distributed Systems*, BSc in Computer Engineering, Universidade de Trás-os-Montes e Alto Douro (UTAD), 2024/2025.

**Authors:** Rodrigo Cardoso, Gonçalo Sousa and João Azevedo
