# OmniPOS Dockerized

This repository contains the containerized version of OmniPOS, designed for deployment on shared VPS environments.

## Architecture

- **Web Frontend**: React + Vite (Served via Nginx)
- **API Backend**: .NET 9.0
- **Database**: SQLite (Persistent via Docker Volumes)

## Deployment Instructions

### 1. Prerequisites
- Docker and Docker Compose installed on your VPS.

### 2. Configuration
Copy the `.env.example` to `.env` and update the values:
```bash
cp .env.example .env
```
Key variables:
- `API_HOST_PORT`: The port on the host to map to the API (default: 5001).
- `WEB_HOST_PORT`: The port on the host to map to the Web Frontend (default: 8080).
- `JWT_KEY`: A secure key for token generation.

### 3. Build and Run
Run the following command to build and start the containers:
```bash
docker-compose up -d --build
```

### 4. Shared VPS Best Practices
- This deployment uses a custom network `omni_network` to isolate services.
- Container names are prefixed with `omni-` to avoid collisions with other deployments on the same host.
- Host ports are configurable via `.env` to avoid port conflicts.

## Volumes
- `omni-db-data`: Stores the SQLite database.
- `omni-upload-data`: Stores uploaded logos and media.
