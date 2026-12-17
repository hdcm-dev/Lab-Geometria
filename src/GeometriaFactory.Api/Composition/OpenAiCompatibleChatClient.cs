using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Microsoft.Extensions.AI;

namespace GeometriaFactory.Api.Composition;

/// <summary>
/// Adaptador mínimo de <see cref="IChatClient"/> para un servidor compatible con OpenAI
/// (<c>POST v1/chat/completions</c>), detrás del mismo puerto que OllamaSharp (`ADR-14016`, condición 5).
/// </summary>
/// <remarks>
/// SIN DEPENDENCIA NUEVA: las pistas y los conceptos usan una respuesta entera, sin herramientas ni
/// imágenes, y eso es un pedido y una respuesta JSON. La conexión la arma <see cref="ModelClientFactory"/>,
/// con la guarda de la condición 8.
/// </remarks>
public sealed class OpenAiCompatibleChatClient(HttpClient http, string model) : IChatClient
{
    public async Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(messages);

        var body = new Dictionary<string, object?>
        {
            ["model"] = options?.ModelId ?? model,
            ["messages"] = messages.Select(message => new { role = message.Role.Value, content = message.Text }).ToArray(),
            ["stream"] = false,
        };

        if (options?.Temperature is { } temperature) { body["temperature"] = temperature; }
        if (options?.TopP is { } topP) { body["top_p"] = topP; }
        if (options?.MaxOutputTokens is { } maxTokens) { body["max_tokens"] = maxTokens; }
        if (options?.ResponseFormat is ChatResponseFormatJson) { body["response_format"] = new { type = "json_object" }; }

        using var response = await http.PostAsJsonAsync("v1/chat/completions", body, cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();

        using var document = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false), cancellationToken: cancellationToken).ConfigureAwait(false);
        var text = document.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString() ?? string.Empty;

        return new ChatResponse(new ChatMessage(ChatRole.Assistant, text)) { ModelId = model };
    }

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var response = await GetResponseAsync(messages, options, cancellationToken).ConfigureAwait(false);

        foreach (var update in response.ToChatResponseUpdates())
        {
            yield return update;
        }
    }

    public object? GetService(Type serviceType, object? serviceKey = null) =>
        serviceKey is null && serviceType.IsInstanceOfType(this) ? this : null;

    public void Dispose() => http.Dispose();
}
