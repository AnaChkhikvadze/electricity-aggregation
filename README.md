# Electricity Aggregation

Downloads electricity usage data from Lithuania's open data portal, filters apartment buildings only and aggregates consumption by region.

## What it does

The worker service runs periodically and:
1. Downloads CSV files from data.gov.lt for the last 4 months
2. Filters records where building type is "Butas" (apartment)
3. Groups by region (TINKLAS field) and sums up P+ (consumed) and P- (produced)
4. Saves aggregated data to PostgreSQL

The API exposes an endpoint to query this data with optional filters.

## Quick start

```bash
docker-compose up --build
```

This starts PostgreSQL, the worker, and the API. Worker will begin downloading data immediately.

API will be at http://localhost:8080

## API

```
GET /api/electricity/aggregated                              # all data
GET /api/electricity/aggregated?region=Kauno regiono tinklas # filter by region
GET /api/electricity/aggregated?month=2024-07                # specific month
GET /api/electricity/aggregated?startMonth=2024-07&endMonth=2024-09  # range
```

Response:
```json
[
  {
    "region": "Kauno regiono tinklas",
    "month": "2024-07",
    "totalConsumed": 3090.81,
    "totalProduced": 0
  }
]
```

## Running locally

Need PostgreSQL running first. Then:

```bash
# worker (downloads and processes data)
cd src/ElectricityAggregation.Worker
dotnet run

# api (separate terminal)
cd src/ElectricityAggregation.Api
dotnet run
```

API runs on http://localhost:5135 locally.

## Tests

```bash
dotnet test
```

## Data source

https://data.gov.lt/datasets/1975/

CSV files follow pattern: `https://data.gov.lt/media/filer_public/{uuid}/{yyyy-mm}.csv`

CSV URLs contain random UUIDs so they can't be auto-discovered - have to add them manually to config when new data is published