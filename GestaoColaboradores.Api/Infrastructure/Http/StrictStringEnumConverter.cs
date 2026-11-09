using System.Text.Json.Serialization;

namespace GestaoColaboradores.Api.Infrastructure.Http;

/// <summary>
/// Conversor de enum para corpos JSON de request: aceita somente o nome do membro C# (PascalCase, sem diferenciar caixa)
/// e rejeita valores numéricos. Aplicado por propriedade, nunca globalmente.
/// </summary>
/// <typeparam name="TEnum">Enum de domínio.</typeparam>
public sealed class StrictStringEnumConverter<TEnum>() : JsonStringEnumConverter<TEnum>(namingPolicy: null, allowIntegerValues: false)
    where TEnum : struct, Enum;
