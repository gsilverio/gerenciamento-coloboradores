using Microsoft.AspNetCore.Identity;

namespace GestaoColaboradores.Api.Infrastructure.Identity;

/// <summary>
/// Usuário autenticável da aplicação. Fica na infraestrutura porque herda do ASP.NET Core Identity;
/// o domínio não depende de identidade. Usuário é global; o acesso a cada tenant vem do vínculo (<c>TenantMembership</c>).
/// </summary>
public sealed class AppUser : IdentityUser<Guid>
{
    /// <summary>Tamanho máximo do nome de exibição.</summary>
    public const int DisplayNameMaxLength = 120;

    /// <summary>Tamanho máximo do e-mail (mesmo limite das colunas do Identity).</summary>
    public const int EmailMaxLength = 256;

    private AppUser()
    {
    }

    /// <summary>Nome apresentado na interface.</summary>
    public string DisplayName { get; private set; } = string.Empty;

    /// <summary>
    /// Usuário inativo não entra nem renova sessão em nenhuma empresa. Desativação global é feita pelo administrador da
    /// plataforma; a empresa retira só o próprio vínculo.
    /// </summary>
    public bool IsActive { get; private set; }

    /// <summary>
    /// Administrador da plataforma: cria tenants e dá suporte a usuários de qualquer tenant. Não lê dados de negócio
    /// de um tenant sem vínculo nele. Concedido por SQL ou pelo provisionamento inicial.
    /// </summary>
    public bool IsPlatformAdmin { get; private set; }

    /// <summary>Enquanto verdadeiro, o servidor só aceita consultar a própria sessão, trocar a senha e sair.</summary>
    public bool MustChangePassword { get; private set; }

    /// <summary>Instante do cadastro (UTC).</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>
    /// Cria um usuário ativo que deve trocar a senha inicial no primeiro acesso.
    /// E-mail e nome já devem chegar validados e sem espaços nas pontas.
    /// </summary>
    public static AppUser Create(string email, string displayName, DateTimeOffset now) => new()
    {
        Id = Guid.CreateVersion7(),
        UserName = email,
        Email = email,
        EmailConfirmed = true,
        DisplayName = displayName,
        IsActive = true,
        MustChangePassword = true,
        CreatedAt = now
    };

    /// <summary>Registra que a senha definida pelo próprio usuário substituiu a inicial.</summary>
    public void CompletePasswordChange() => MustChangePassword = false;

    /// <summary>
    /// Substitui a senha por uma provisória entregue por quem administra, com troca obrigatória no próximo acesso, e
    /// desbloqueia o login. O hash vem do Identity; a revogação das sessões fica com quem grava (security stamp).
    /// </summary>
    public void ResetToTemporaryPassword(string passwordHash)
    {
        ArgumentException.ThrowIfNullOrEmpty(passwordHash);
        PasswordHash = passwordHash;
        MustChangePassword = true;
        AccessFailedCount = 0;
        LockoutEnd = null;
    }

    /// <summary>Concede a administração da plataforma (provisionamento inicial ou outro administrador).</summary>
    public void GrantPlatformAdmin() => IsPlatformAdmin = true;

    /// <summary>Retira a administração da plataforma. A regra do último administrador fica no handler.</summary>
    public void RevokePlatformAdmin() => IsPlatformAdmin = false;

    /// <summary>
    /// Altera o nome de exibição (vale em todas as empresas) e a situação global. Quem grava renova o security stamp ao
    /// desativar, revogando as sessões. Nome já validado e sem espaços nas pontas.
    /// </summary>
    public void Update(string displayName, bool isActive)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);
        DisplayName = displayName;
        IsActive = isActive;
    }
}
