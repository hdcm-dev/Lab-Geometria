using Microsoft.Extensions.Configuration;

namespace GeometriaFactory.Infrastructure.AI;

/// <summary>
/// LAS <c>AI__*</c> DEL ENTORNO YA NO CONFIGURAN NADA (`ADR-14016`, condiciones 3 y 6). Esta lista las
/// nombra para que <c>/estado</c> y el panel avisen que se ignoran: por su nombre, nunca por su valor.
/// </summary>
/// <remarks>
/// Se marcan también las variantes parecidas (<c>IA__…</c>, <c>AI_Model</c>): en PushDispatch una clave con
/// nombre parecido dejó la IA apagada en silencio (`ADR-14015`, motivo heredado). Una variable ajena que
/// empieza igual —en el entorno de los agentes existe <c>AI_AGENT</c>— no es de este producto.
/// </remarks>
public sealed record IgnoredAiSettings(IReadOnlyList<string> Names)
{
    private static readonly HashSet<string> FormerKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        "Endpoint", "Model", "TimeoutSeconds", "MaxObservations", "KeepAlive", "HintsEnabled",
        "ConceptsEnabled", "ConceptsModelWriter",
    };

    public static IgnoredAiSettings From(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var names = configuration.GetSection(AiOptions.SectionName).GetChildren()
            .Select(child => $"{AiOptions.SectionName}__{child.Key}")
            .Concat(configuration.GetChildren()
                .Select(child => child.Key)
                .Where(key => string.Equals(key, "IA", StringComparison.OrdinalIgnoreCase)
                    || ((key.StartsWith("AI_", StringComparison.OrdinalIgnoreCase) || key.StartsWith("IA_", StringComparison.OrdinalIgnoreCase))
                        && FormerKeys.Contains(key[3..].TrimStart('_'))))
                .Select(key => key + "__…"))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.Ordinal)
            .ToArray();

        return new(names);
    }
}
