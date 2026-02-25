﻿# Hornetsecurity Technical Assignment

## Overview

This solution implements a distributed hash processing system using:

- .NET 8
- C#
- RabbitMQ
- MariaDB
- Docker Compose

The system consists of two applications:

- **HashGenerator.Api** (REST API)
- **HashProcessor.Worker** (Background processor)

---

## Architecture

### 1️ HashGenerator.Api

REST API responsible for generating and publishing hashes.

**Endpoints:**

- `POST /hashes`
  - Generates 40,000 random SHA1 hashes
  - Splits them into batches
  - Publishes batches in parallel to RabbitMQ

- `GET /hashes`
  - Returns number of hashes grouped by date
  - Reads from a pre-aggregated table (`hashCounts`)

---

### 2️ HashProcessor.Worker

Background worker that:

- Connects to RabbitMQ
- Processes 4 messages in parallel
- RabbitMQ `prefetchCount` is set to match parallelism
- Uses `SemaphoreSlim` to control concurrency
- Saves hashes to database
- Maintains aggregated daily counts

---

## Idempotency & Data Consistency

The system guarantees idempotent processing:

- Each message contains a `MessageId` (GUID)
- `hashes.MessageId` has a **UNIQUE constraint**
- Insert uses `INSERT IGNORE`
- If a message is redelivered, it is safely ignored
- Daily aggregate is incremented only if a new row was inserted

Both operations (hash insert + aggregate update) execute inside a database transaction to ensure consistency.

---

## Database Schema

### Table: `hashes`

- `Id` (bigint, primary key)
- `MessageId` (binary(16), unique)
- `Sha1` (varchar(40))
- `Date` (date, indexed)

### Table: `hashCounts`

- `Date` (date, primary key)
- `Count` (bigint)

---

- All raw SQL uses `ExecuteSqlInterpolatedAsync`
- Queries are parameterized
- Protected against SQL injection
- RabbitMQ channels are not shared across threads

---

## How to Run

### Prerequisites

- Docker Desktop installed

### Start the system

```bash
docker compose up --build
```

- RabbitMQ Management UI - http://localhost:15672 - default credentials - guest / guest
- API URL - http://localhost:5000 - uses swagger to call endpoints


## Architecture Diagram

```mermaid
flowchart LR

    subgraph Client
        C[Client]
    end

    subgraph API["HashGenerator.Api"]
        A1[POST /hashes]
        A2[GET /hashes]
        A3[Batch Publisher]
    end

    subgraph MQ["RabbitMQ"]
        Q[(hashes queue)]
    end

    subgraph Worker["HashProcessor.Worker"]
        W1[Consumer<br/>Parallel Processing]
        W2[Idempotent Insert<br/>INSERT IGNORE]
        W3[Transactional Update<br/>hashCounts]
    end

    subgraph DB["MariaDB"]
        D1[(hashes)]
        D2[(hashCounts)]
    end

    C --> A1
    C --> A2

    A1 --> A3
    A3 --> Q

    Q --> W1
    W1 --> W2
    W2 --> D1
    W2 --> W3
    W3 --> D2

    A2 --> D2
