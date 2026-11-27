using System.Buffers.Text;
using System.Security.Cryptography;
using GestaoColaboradores.Api.Domain.Tenants;

namespace GestaoColaboradores.Api.Domain.Collaborators;

/// <summary>
/// Link do cadastro público na base de colaboradores ("Trabalhe Conosco") de uma empresa: um por tenant, com código opaco de
/// 192 bits (sem relação com o nome nem com o id da empresa) e validade de <see cref="Lifetime"/>. Renovar mantém o código e
/// estende o prazo; gerar outro troca o código e o anterior deixa de valer na hora.
/// </summary>
public sealed class SignUpLink : ITenantOwned
{
    /// <summary>Tamanho do código em base64url (24 bytes).</summary>
    public const int CodeLength = 32;

    private const int CodeBytes = 24;

    /// <summary>Validade do link a partir da geração ou da renovação.</summary>
    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(7);

    private SignUpLink()
    {
        Code = string.Empty;
    }

    /// <summary>Identificador (UUID v7).</summary>
    public Guid Id { get; private set; }

    /// <inheritdoc />
    public Guid TenantId { get; private set; }

    /// <summary>Código do endereço público, único no sistema.</summary>
    public string Code { get; private set; }

    /// <summary>Fim da validade (UTC).</summary>
    public DateTimeOffset ExpiresAt { get; private set; }

    /// <summary>Token de concorrência renovado a cada alteração.</summary>
    public Guid Version { get; private set; }

    /// <summary>Instante da primeira geração (UTC).</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Instante da última geração ou renovação (UTC).</summary>
    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>Primeiro link da empresa, válido por <see cref="Lifetime"/>.</summary>
    public static SignUpLink Issue(Guid tenantId, DateTimeOffset now)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant obrigatório.", nameof(tenantId));
        return new SignUpLink
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            Code = NewCode(),
            ExpiresAt = now.Add(Lifetime).ToUniversalTime(),
            Version = Guid.CreateVersion7(),
            CreatedAt = now,
            UpdatedAt = now,
        };
    }

    /// <summary>Renova o prazo mantendo o código (<paramref name="keepCode"/>) ou gera outro código, invalidando o anterior.</summary>
    public void Reissue(bool keepCode, DateTimeOffset now)
    {
        if (!keepCode)
            Code = NewCode();
        ExpiresAt = now.Add(Lifetime).ToUniversalTime();
        Version = Guid.CreateVersion7();
        UpdatedAt = now;
    }

    /// <summary>Indica se o prazo terminou.</summary>
    public bool IsExpiredAt(DateTimeOffset now) => now >= ExpiresAt;

    private static string NewCode() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(CodeBytes));
}
