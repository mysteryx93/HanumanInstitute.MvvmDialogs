using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading;

namespace MvvmDialogs.Samples.PhotoCraft;

/// <summary>
/// Sends authenticated requests to one PhotoCraft desktop control endpoint.
/// </summary>
public class PhotoCraftControlClient(int port, string token)
{
    // Authenticates and sends one request on a fresh connection.
    // The parameters accepted by the method.
    // Cancels the request when the editor exits.
    public async Task<JsonElement> CallAsync(string method, object? parameters, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(15));
        using var connection = new TcpClient(AddressFamily.InterNetwork);
        await connection.ConnectAsync(IPAddress.Loopback, port, timeout.Token);
        using var stream = connection.GetStream();
        using var reader = new StreamReader(stream, Encoding.UTF8, leaveOpen: true);
        using var writer = new StreamWriter(stream, new UTF8Encoding(false), leaveOpen: true);
        await ExchangeAsync(
            1,
            "auth",
            new
            {
                token
            });
        return await ExchangeAsync(
            2,
            method,
            parameters ?? new
            {
            });

        async Task<JsonElement> ExchangeAsync(int id, string command, object args)
        {
            var request = JsonSerializer.Serialize(
                new
                {
                    id,
                    method = command,
                    @params = args
                });
            await writer.WriteLineAsync(request.AsMemory(), timeout.Token);
            await writer.FlushAsync(timeout.Token);
            var reply = await reader.ReadLineAsync(timeout.Token)
                        ?? throw new IOException("PhotoCraft closed its control connection.");
            using var json = JsonDocument.Parse(reply);
            var response = json.RootElement;
            if (response.GetProperty("id").GetInt32() != id)
            {
                throw new IOException("PhotoCraft returned an unexpected response.");
            }
            if (!response.GetProperty("ok").GetBoolean())
            {
                var error = response.GetProperty("error");
                throw new IOException(error.ValueKind == JsonValueKind.String ? error.GetString() : error.ToString());
            }
            return response.GetProperty("result").Clone();
        }
    }
}
