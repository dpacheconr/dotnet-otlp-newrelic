using System.Net.Http.Headers;
using ProtoBuf;

namespace CsharpOtelDemo;

public class ConsoleLogger
{
    public void WriteDebug(string message) =>
        Console.WriteLine($"[{DateTime.UtcNow:HH:mm:ss.fff}] [DEBUG] {message}");

    public void WriteError(string message) =>
        Console.Error.WriteLine($"[{DateTime.UtcNow:HH:mm:ss.fff}] [ERROR] {message}");
}

public class NewRelicOtlpClient
{
    private readonly HttpClient _client;
    private readonly Uri _endpoint;
    private readonly ConsoleLogger _logger;

    public NewRelicOtlpClient(string endpoint, string apiKey, ConsoleLogger logger)
    {
        _logger = logger;
        _endpoint = new Uri(endpoint);
        _client = new HttpClient();
        _client.DefaultRequestHeaders.Add("api-key", apiKey);
        _client.DefaultRequestHeaders.Accept.Add(
            new MediaTypeWithQualityHeaderValue("application/x-protobuf"));
    }

    public async Task SendBatchAsync(ExportLogsServiceRequest request)
    {
        try
        {
            byte[] payload;
            using (var ms = new MemoryStream())
            {
                Serializer.Serialize(ms, request);
                payload = ms.ToArray();
            }

            _logger.WriteDebug($"Payload size: {payload.Length} bytes");

            if (payload.Length == 0)
            {
                _logger.WriteError("Payload is 0 bytes — serialization produced nothing. Check protobuf field numbers.");
                return;
            }

            var content = new ByteArrayContent(payload);
            content.Headers.ContentType = new MediaTypeHeaderValue("application/x-protobuf");

            Console.WriteLine();
            Console.WriteLine("--- REQUEST ---");
            Console.WriteLine($"POST {_endpoint}");
            foreach (var header in _client.DefaultRequestHeaders)
            {
                if (header.Key.Equals("api-key", StringComparison.OrdinalIgnoreCase))
                {
                    var val = string.Concat(header.Value);
                    Console.WriteLine($"  {header.Key}: ***{new string(val.TakeLast(4).ToArray())}");
                }
                else
                    Console.WriteLine($"  {header.Key}: {string.Join(", ", header.Value)}");
            }
            Console.WriteLine($"  Content-Type: {content.Headers.ContentType}");
            Console.WriteLine($"  Content-Length: {payload.Length}");
            Console.WriteLine("---------------");

            _logger.WriteDebug("Sending OTLP log batch to New Relic...");
            var resp = await _client.PostAsync(_endpoint, content).ConfigureAwait(false);

            Console.WriteLine();
            Console.WriteLine("--- RESPONSE ---");
            Console.WriteLine($"  Status: {(int)resp.StatusCode} {resp.ReasonPhrase}");
            foreach (var header in resp.Headers)
                Console.WriteLine($"  {header.Key}: {string.Join(", ", header.Value)}");

            string body = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
            Console.WriteLine($"  Body: {(string.IsNullOrWhiteSpace(body) ? "(empty)" : body)}");
            Console.WriteLine("----------------");

            if (resp.IsSuccessStatusCode)
                _logger.WriteDebug("Export succeeded.");
            else
                _logger.WriteError($"Export failed. StatusCode={resp.StatusCode} ({(int)resp.StatusCode}), Reason={resp.ReasonPhrase}");
        }
        catch (HttpRequestException ex)
        {
            _logger.WriteError($"Network/TLS error: {ex.Message}");
            if (ex.InnerException != null)
                _logger.WriteError($"  Inner: {ex.InnerException.Message}");
            _logger.WriteError(ex.StackTrace ?? "");
        }
        catch (Exception ex)
        {
            _logger.WriteError($"Unexpected exception: {ex.GetType().Name}: {ex.Message}");
            _logger.WriteError(ex.StackTrace ?? "");
        }
    }
}
