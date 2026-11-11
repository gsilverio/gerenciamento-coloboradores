using Microsoft.AspNetCore.Identity;

namespace GestaoColaboradores.Api.Infrastructure.Identity;

/// <summary>
/// Usuário autenticável da aplicação. Fica na infraestrutura porque herda do ASP.NET Core Identity;
/// o domínio não depende de identidade. Sem papéis nesta etapa: todo usuário ativo tem acesso total.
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

    /// <summary>Usuário inativo não entra nem renova sessão. Desativação é feita pelo desenvolvedor via SQL.</summary>
    public bool IsActive { get; private set; }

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
}
