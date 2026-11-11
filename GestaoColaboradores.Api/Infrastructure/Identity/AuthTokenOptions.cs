namespace GestaoColaboradores.Api.Infrastructure.Identity;

/// <summary>Duração das credenciais e local das chaves que as protegem (seção <c>Authentication</c>).</summary>
public sealed class AuthTokenOptions
{
    /// <summary>Validade do access token. Curta, porque não pode ser revogado antes de expirar.</summary>
    public TimeSpan AccessTokenLifetime { get; init; } = TimeSpan.FromMinutes(15);

    /// <summary>Validade do refresh token (cookie HttpOnly). Revogável pelo security stamp.</summary>
    public TimeSpan RefreshTokenLifetime { get; init; } = TimeSpan.FromDays(7);

    /// <summary>
    /// Diretório das chaves do Data Protection (relativo ao content root). Precisa persistir entre reinícios,
    /// ou todas as sessões são invalidadas.
    /// </summary>
    public string KeysPath { get; init; } = "App_Data/keys";
}

/// <summary>Chave do endpoint de provisionamento de usuários (seção <c>Provisioning</c>).</summary>
public sealed class ProvisioningOptions
{
    /// <summary>Tamanho mínimo aceito para a chave.</summary>
    public const int MinimumKeyLength = 32;

    /// <summary>Segredo exigido no header <c>X-Provisioning-Key</c>. Vazio desliga o endpoint (404).</summary>
    public string? Key { get; init; }
}
