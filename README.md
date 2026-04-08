# dotnet-otlp-newrelic

A minimal C# / .NET demo that sends OpenTelemetry logs to **New Relic** via the OTLP HTTP protocol — without depending on the full OpenTelemetry .NET SDK.

Useful for:
- Troubleshooting OTLP connectivity issues to New Relic
- Understanding the raw wire format of OTLP log exports
- Learning how to hand-roll an OTLP client using protobuf-net

## How it works

1. Reads `NEW_RELIC_API_KEY` from the environment
2. Performs a TCP connectivity check to the OTLP endpoint
3. Builds a sample `ExportLogsServiceRequest` protobuf payload with INFO / WARN / ERROR records
4. POSTs the binary payload to the New Relic OTLP ingest endpoint
5. Prints the full request / response to stdout

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- A New Relic account with an **Ingest – License** API key (not a User key)

## Quick start

```bash
# 1. Clone
git clone https://github.com/dpacheconr/dotnet-otlp-newrelic.git
cd dotnet-otlp-newrelic

# 2. Set your New Relic Ingest License key
export NEW_RELIC_API_KEY=your_license_key_here

# 3. Run
dotnet run
```

### Optional: override the endpoint

The default endpoint targets the **US** New Relic data center. For EU accounts:

```bash
export NEW_RELIC_OTLP_ENDPOINT=https://otlp.eu01.nr-data.net:4318/v1/logs
```

| Region | Endpoint |
|--------|----------|
| US (default) | `https://otlp.nr-data.net:4318/v1/logs` |
| EU | `https://otlp.eu01.nr-data.net:4318/v1/logs` |

## Expected output

```
=== New Relic OTLP Log Export Test ===
Endpoint : https://otlp.nr-data.net:4318/v1/logs
API Key  : ***XXXX

[*] Checking TCP connectivity to otlp.nr-data.net:4318...
    OK — TCP connection established.

[*] Sending 3 log records...

--- REQUEST ---
POST https://otlp.nr-data.net:4318/v1/logs
  api-key: ***XXXX
  Accept: application/x-protobuf
  Content-Type: application/x-protobuf
  Content-Length: 248
---------------

--- RESPONSE ---
  Status: 200 OK
  Body: (empty)
----------------

=== Done ===
```

## Verifying logs in New Relic

After a successful run, query your account:

```sql
FROM Log SELECT *
WHERE service.name = 'csharpoteldemo'
SINCE 5 minutes ago
```

## Troubleshooting

| Symptom | Likely cause |
|---------|-------------|
| `ERROR: Set the NEW_RELIC_API_KEY…` | Environment variable not set |
| TCP TIMEOUT | Firewall blocking port 4318 — try allowing outbound TCP to `otlp.nr-data.net:4318` |
| HTTP 403 | Wrong key type — must be an **Ingest – License** key, not a User API key |
| HTTP 200 but no logs appear | Wrong region endpoint; allow ~30 s for ingestion |

## Project structure

| File | Purpose |
|------|---------|
| `Program.cs` | Entry point — config, connectivity check, build + send payload |
| `NewRelicOtlpClient.cs` | HTTP client that serializes and POSTs the protobuf payload |
| `ProtoModels.cs` | Hand-written protobuf-net models matching the OTLP log schema |
