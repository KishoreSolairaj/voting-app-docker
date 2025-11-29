# Voting App 

A distributed, multi-tier voting application demonstrating microservices architecture with containerized services communicating over a custom network.


---

##  Overview

This project demonstrates a real-world distributed voting system with the following workflow:

1. **Users cast votes** through a Python web interface
2. **Votes are queued** in Redis for high-speed processing
3. **A .NET Worker** processes votes asynchronously from Redis to PostgreSQL
4. **Vote results are persisted** in PostgreSQL database
5. **A Node.js frontend** displays real-time voting results

**Tech Stack:**
- **Frontend (Voting)**: Python + Flask
- **Message Queue**: Redis
- **Background Worker**: .NET 7.0
- **Database**: PostgreSQL 15
- **Frontend (Results)**: Node.js + Express
- **Container Runtime**: Podman/Docker

---

##  Architecture

```
┌─────────────────┐      ┌─────────┐      ┌──────────────┐      ┌────────────┐      ┌─────────────────┐
│  Python Voting  │─────▶│  Redis  │─────▶│ .NET Worker  │─────▶│ PostgreSQL │◀─────│  Node.js Result │
│   App (Flask)   │      │ (Queue) │      │ (Processor)  │      │    (DB)    │      │   (Dashboard)   │
│   Port: 5000    │      │         │      │              │      │ Port: 5432 │      │   Port: 3000    │
└─────────────────┘      └─────────┘      └──────────────┘      └────────────┘      └─────────────────┘
         │                                                                                      │
         └──────────────────────────────── votenet ────────────────────────────────────────────┘
```

**Data Flow:**
1. User votes via Python app → Vote sent to Redis
2. .NET Worker polls Redis → Processes and updates PostgreSQL
3. Node.js frontend queries PostgreSQL → Displays live results

---

##  Prerequisites

Before you begin, ensure you have the following installed:

- **Podman** (or Docker) - [Install Podman](https://podman.io/getting-started/installation)
- **.NET SDK 7.0+** - For building the worker
- **Node.js 18+** - For the results frontend
- **PostgreSQL Client** (optional) - For database management
- **Git** - To clone the repository

**Verify installations:**
```bash
podman --version
dotnet --version
node --version
psql --version
```

---

##  Quick Start

### Option 1: Using Pre-built Images (Fastest)

```bash
# 1. Create network
podman network create votenet

# 2. Start all services
podman run -d --name redis --network votenet redis:latest

podman run -d --name postgres --network votenet \
  -e POSTGRES_USER=postgres \
  -e POSTGRES_PASSWORD=postgres \
  -e POSTGRES_DB=voting \
  -p 5432:5432 \
  postgres:15

podman run -d --name voting-app --network votenet \
  -e REDIS_HOST=redis \
  -p 5000:5000 \
  voting-python:latest

podman run -d --name voting-worker --network votenet \
  -e REDIS_HOST=redis \
  -e POSTGRES_HOST=postgres \
  -e POSTGRES_USER=postgres \
  -e POSTGRES_PASSWORD=postgres \
  -e POSTGRES_DB=voting \
  voting-worker:latest

podman run -d --name voting-frontend --network votenet \
  -e POSTGRES_HOST=postgres \
  -e POSTGRES_USER=postgres \
  -e POSTGRES_PASSWORD=postgres \
  -e POSTGRES_DB=voting \
  -p 3000:3000 \
  voting-node-frontend:latest

# 3. Initialize database
podman exec -it postgres psql -U postgres -d voting -c "
CREATE TABLE IF NOT EXISTS votes (
    item VARCHAR(50) PRIMARY KEY,
    count INT NOT NULL DEFAULT 0,
    updated_at TIMESTAMP DEFAULT NOW()
);"

# 4. Access the apps
echo "Voting App: http://localhost:5000"
echo "Results Dashboard: http://localhost:3000"
```

---

##  Detailed Setup

### Step 1: Create Custom Network

All containers need to communicate, so create a custom network:

```bash
podman network create votenet
```

**Verify network:**
```bash
podman network ls
podman network inspect votenet
```

---

### Step 2: Start Redis Container

Redis acts as a fast in-memory queue for votes:

```bash
podman run -d \
  --name redis \
  --network votenet \
  redis:latest
```

**Verify Redis is running:**
```bash
podman ps | grep redis
podman logs redis
```

---

### Step 3: Start PostgreSQL Container

PostgreSQL stores persistent vote data:

```bash
podman run -d \
  --name postgres \
  --network votenet \
  -e POSTGRES_USER=postgres \
  -e POSTGRES_PASSWORD=postgres \
  -e POSTGRES_DB=voting \
  -p 5432:5432 \
  postgres:15
```

**Verify PostgreSQL:**
```bash
podman logs postgres
podman exec -it postgres psql -U postgres -c "SELECT version();"
```

---

### Step 4: Initialize Database Schema

Create the `votes` table in PostgreSQL:

```bash
podman exec -it postgres psql -U postgres -d voting
```

Inside the PostgreSQL prompt, run:

```sql
CREATE TABLE IF NOT EXISTS votes (
    item VARCHAR(50) PRIMARY KEY,
    count INT NOT NULL DEFAULT 0,
    updated_at TIMESTAMP DEFAULT NOW()
);

-- Verify table creation
\dt
\d votes

-- Exit psql
\q
```

**Alternative (one-liner):**
```bash
podman exec -it postgres psql -U postgres -d voting -c "
CREATE TABLE IF NOT EXISTS votes (
    item VARCHAR(50) PRIMARY KEY,
    count INT NOT NULL DEFAULT 0,
    updated_at TIMESTAMP DEFAULT NOW()
);"
```

---

### Step 5: Build and Run Python Voting App

**Project Structure:**
```
voting-python/
├── Dockerfile
├── app.py
├── requirements.txt
└── templates/
    └── index.html
```

**Build the image:**
```bash
cd voting-python
podman build -t voting-python:latest .
```

**Run the container:**
```bash
podman run -d \
  --name voting-app \
  --network votenet \
  -e REDIS_HOST=redis \
  -e REDIS_PORT=6379 \
  -p 5000:5000 \
  voting-python:latest
```

**Test the app:**
```bash
curl http://localhost:5000
```

---

### Step 6: Build and Run .NET Worker

**Project Structure:**
```
voting-worker/
├── Dockerfile
├── Program.cs
├── Worker.csproj
└── appsettings.json
```

**Build the image:**
```bash
cd voting-worker
podman build -t voting-worker:latest .
```

**Run the container:**
```bash
podman run -d \
  --name voting-worker \
  --network votenet \
  -e REDIS_HOST=redis \
  -e REDIS_PORT=6379 \
  -e POSTGRES_HOST=postgres \
  -e POSTGRES_PORT=5432 \
  -e POSTGRES_USER=postgres \
  -e POSTGRES_PASSWORD=postgres \
  -e POSTGRES_DB=voting \
  voting-worker:latest
```

**Monitor worker logs:**
```bash
podman logs -f voting-worker
```

---

### Step 7: Build and Run Node.js Results Frontend

**Project Structure:**
```
voting-node-frontend/
├── Dockerfile
├── server.js
├── package.json
└── public/
    └── index.html
```

**Build the image:**
```bash
cd voting-node-frontend
podman build -t voting-node-frontend:latest .
```

**Run the container:**
```bash
podman run -d \
  --name voting-frontend \
  --network votenet \
  -e POSTGRES_HOST=postgres \
  -e POSTGRES_PORT=5432 \
  -e POSTGRES_USER=postgres \
  -e POSTGRES_PASSWORD=postgres \
  -e POSTGRES_DB=voting \
  -p 3000:3000 \
  voting-node-frontend:latest
```

**Test the frontend:**
```bash
curl http://localhost:3000
```

---

## Environment Variables

### Python Voting App
| Variable | Default | Description |
|----------|---------|-------------|
| `REDIS_HOST` | `redis` | Redis container hostname |
| `REDIS_PORT` | `6379` | Redis port |

### .NET Worker
| Variable | Default | Description |
|----------|---------|-------------|
| `REDIS_HOST` | `redis` | Redis container hostname |
| `REDIS_PORT` | `6379` | Redis port |
| `POSTGRES_HOST` | `postgres` | PostgreSQL hostname |
| `POSTGRES_PORT` | `5432` | PostgreSQL port |
| `POSTGRES_USER` | `postgres` | Database username |
| `POSTGRES_PASSWORD` | `postgres` | Database password |
| `POSTGRES_DB` | `voting` | Database name |

### Node.js Results Frontend
| Variable | Default | Description |
|----------|---------|-------------|
| `POSTGRES_HOST` | `postgres` | PostgreSQL hostname |
| `POSTGRES_PORT` | `5432` | PostgreSQL port |
| `POSTGRES_USER` | `postgres` | Database username |
| `POSTGRES_PASSWORD` | `postgres` | Database password |
| `POSTGRES_DB` | `voting` | Database name |
| `PORT` | `3000` | Frontend server port |

---

## Accessing the Application

Once all containers are running:

| Service | URL | Description |
|---------|-----|-------------|
| **Voting Interface** | http://localhost:5000 | Cast your votes here |
| **Results Dashboard** | http://localhost:3000 | View real-time results |
| **PostgreSQL** | `localhost:5432` | Database (use psql or pgAdmin) |
| **Redis** | `localhost:6379` | Cache (use redis-cli) |

---




## Project Structure

```
police-voting-app/
├── README.md
├── docker-compose.yml (optional)
├── voting-python/
│   ├── Dockerfile
│   ├── app.py
│   ├── requirements.txt
│   └── templates/
│       └── index.html
├── voting-worker/
│   ├── Dockerfile
│   ├── Program.cs
│   ├── Worker.csproj
│   └── appsettings.json
└── voting-node-frontend/
    ├── Dockerfile
    ├── server.js
    ├── package.json
    └── public/
        └── index.html
```

---


##  Authors

- **KISHORE S** - Initial work

---

## Support

For issues and questions:
- Contact: talktokishoresolairaj@gamil.com

---
