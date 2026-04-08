using System.Net.Sockets;
using CsharpOtelDemo;

// ── Config ──────────────────────────────────────────────────────────────────
string? apiKey = Environment.GetEnvironmentVariable("NEW_RELIC_API_KEY");
string endpoint = Environment.GetEnvironmentVariable("NEW_RELIC_OTLP_ENDPOINT")
                  ?? "https://otlp.nr-data.net:4318/v1/logs";

if (string.IsNullOrWhiteSpace(apiKey))
{
    Console.Error.WriteLine("ERROR: Set the NEW_RELIC_API_KEY environment variable before running.");
    Console.Error.WriteLine("  export NEW_RELIC_API_KEY=your_license_key_here");
    Environment.Exit(1);
}

var logger = new ConsoleLogger();
string maskedKey = apiKey.Length > 4 ? $"***{apiKey[^4..]}" : "****";

Console.WriteLine("=== New Relic OTLP Log Export Test ===");
Console.WriteLine($"Endpoint : {endpoint}");
Console.WriteLine($"API Key  : {maskedKey}");
Console.WriteLine();

// ── Connectivity check ───────────────────────────────────────────────────────
var uri = new Uri(endpoint);
int port = uri.Port > 0 ? uri.Port : (uri.Scheme == "https" ? 443 : 80);

Console.WriteLine($"[*] Checking TCP connectivity to {uri.Host}:{port}...");
try
{
    using var tcp = new TcpClient();
    var connectTask = tcp.ConnectAsync(uri.Host, port);
    if (await Task.WhenAny(connectTask, Task.Delay(5000)) == connectTask)
    {
        await connectTask; // rethrow if faulted
        Console.WriteLine($"    OK — TCP connection established.");
    }
    else
    {
        Console.Error.WriteLine($"    TIMEOUT — could not reach {uri.Host}:{port} within 5s.");
        Console.Error.WriteLine("    Check firewall rules or the endpoint URL.");
    }
}
catch (Exception ex)
{
    Console.Error.WriteLine($"    FAILED — {ex.Message}");
    Console.Error.WriteLine("    Possible causes: DNS failure, wrong host, firewall blocking.");
}

Console.WriteLine();

// ── Build sample log batch ───────────────────────────────────────────────────
ulong nowNano = (ulong)(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() * 1_000_000L);

var request = new ExportLogsServiceRequest
{
    ResourceLogs =
    [
        new ResourceLogs
        {
            Resource = new Resource
            {
                Attributes =
                [
                    new KeyValue { Key = "service.name",    Value = new AnyValue { StringValue = "csharpoteldemo" } },
                    new KeyValue { Key = "host.name",       Value = new AnyValue { StringValue = Environment.MachineName } },
                    new KeyValue { Key = "telemetry.sdk.language", Value = new AnyValue { StringValue = "dotnet" } },
                ]
            },
            ScopeLogs =
            [
                new ScopeLogs
                {
                    Scope = new InstrumentationScope { Name = "CsharpOtelDemo.TestHarness" },
                    LogRecords =
                    [
                        new LogRecord
                        {
                            TimeUnixNano = nowNano,
                            SeverityText = "INFO",
                            Body = new AnyValue { StringValue = "Test INFO log from csharpoteldemo" },
                            Attributes =
                            [
                                new KeyValue { Key = "test.run", Value = new AnyValue { StringValue = "true" } }
                            ]
                        },
                        new LogRecord
                        {
                            TimeUnixNano = nowNano + 1_000_000,
                            SeverityText = "WARN",
                            Body = new AnyValue { StringValue = "Test WARN log from csharpoteldemo" },
                            Attributes =
                            [
                                new KeyValue { Key = "test.run", Value = new AnyValue { StringValue = "true" } }
                            ]
                        },
                        new LogRecord
                        {
                            TimeUnixNano = nowNano + 2_000_000,
                            SeverityText = "ERROR",
                            Body = new AnyValue { StringValue = "Test ERROR log from csharpoteldemo" },
                            Attributes =
                            [
                                new KeyValue { Key = "test.run",   Value = new AnyValue { StringValue = "true" } },
                                new KeyValue { Key = "error.type", Value = new AnyValue { StringValue = "SimulatedError" } }
                            ]
                        }
                    ]
                }
            ]
        }
    ]
};

Console.WriteLine($"[*] Sending {request.ResourceLogs[0].ScopeLogs[0].LogRecords.Count} log records...");

// ── Send ─────────────────────────────────────────────────────────────────────
var client = new NewRelicOtlpClient(endpoint, apiKey, logger);
await client.SendBatchAsync(request);

Console.WriteLine();
Console.WriteLine("=== Done ===");
Console.WriteLine("If HTTP 200 was returned but logs don't appear in New Relic:");
Console.WriteLine("  1. Verify the account region: US → otlp.nr-data.net, EU → otlp.eu01.nr-data.net");
Console.WriteLine("  2. Confirm the API key is an Ingest – License key (not a User key)");
Console.WriteLine("  3. Query in NR: FROM Log SELECT * WHERE service.name = 'csharpoteldemo' SINCE 5 minutes ago");
