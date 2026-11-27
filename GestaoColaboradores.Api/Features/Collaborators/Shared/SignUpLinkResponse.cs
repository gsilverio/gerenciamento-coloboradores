using GestaoColaboradores.Api.Domain.Collaborators;

namespace GestaoColaboradores.Api.Features.Collaborators.Shared;

/// <summary>Link do cadastro público na base, para a coordenação.</summary>
/// <param name="Code">Código usado no endereço público; nulo se ainda não foi gerado.</param>
/// <param name="ExpiresAt">Fim da validade (UTC).</param>
/// <param name="IsExpired">O prazo terminou.</param>
/// <param name="Version">Versão do link, enviada de volta ao renovar ou gerar outro; nula se ainda não existe.</param>
public sealed record SignUpLinkResponse(string? Code, DateTimeOffset? ExpiresAt, bool IsExpired, Guid? Version)
{
    internal static readonly SignUpLinkResponse None = new(null, null, false, null);

    internal static SignUpLinkResponse From(SignUpLink link, DateTimeOffset now) => new(link.Code, link.ExpiresAt, link.IsExpiredAt(now), link.Version);
}
