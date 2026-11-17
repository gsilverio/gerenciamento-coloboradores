namespace GestaoColaboradores.Api.Features.Platform.Shared;

/// <summary>Empresa (tenant) vista pela plataforma.</summary>
/// <param name="Id">Identificador.</param>
/// <param name="Name">Nome.</param>
/// <param name="Slug">Identificador público (link do "Trabalhe Conosco").</param>
/// <param name="IsActive">Empresa ativa.</param>
/// <param name="MemberCount">Usuários com vínculo ativo.</param>
/// <param name="Version">Versão, exigida na alteração (<c>expectedVersion</c>).</param>
/// <param name="CreatedAt">Criação (UTC).</param>
public sealed record PlatformTenantResponse(Guid Id, string Name, string Slug, bool IsActive, int MemberCount, Guid Version, DateTimeOffset CreatedAt);

/// <summary>Mensagens das rotas de plataforma.</summary>
public static class PlatformMessages
{
    /// <summary>Empresa inexistente.</summary>
    public const string TenantNotFound = "Empresa não encontrada.";

    /// <summary>Usuário inexistente.</summary>
    public const string UserNotFound = "Usuário não encontrado.";

    /// <summary>Vínculo inexistente na empresa informada.</summary>
    public const string MembershipNotFound = "Vínculo não encontrado nesta empresa.";

    /// <summary>Alteração sobre versão desatualizada.</summary>
    public const string StaleVersion = "O registro foi alterado por outra pessoa. Recarregue e tente novamente.";
}
