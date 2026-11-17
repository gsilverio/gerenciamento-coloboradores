using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Features.Auth.Shared;
using GestaoColaboradores.Api.Infrastructure.Identity;
using GestaoColaboradores.Api.Infrastructure.Tenancy;
using Microsoft.AspNetCore.Identity;

namespace GestaoColaboradores.Api.Features.Auth.Login;

/// <summary>Credenciais de acesso.</summary>
/// <param name="Email">E-mail cadastrado.</param>
/// <param name="Password">Senha.</param>
public sealed record LoginRequest(string? Email, string? Password);

/// <summary>
/// Autentica por e-mail e senha. Falhas contam para o bloqueio temporário (5 tentativas → 15 min) e recebem
/// sempre a mesma resposta; e-mail inexistente também calcula um hash para não ser reconhecido pelo tempo.
/// </summary>
public sealed class LoginCommandHandler(
    UserManager<AppUser> userManager,
    SignInManager<AppUser> signInManager,
    IPasswordHasher<AppUser> passwordHasher,
    AuthTokenService tokens,
    TenantAccess tenantAccess,
    ILogger<LoginCommandHandler> logger)
{
    private static readonly AppUser TimingUser = AppUser.Create("timing@invalid.local", "timing", DateTimeOffset.UnixEpoch);
    private static string? _timingHash;

    /// <summary>
    /// Valida as credenciais e emite access e refresh token. Com exatamente um tenant acessível a sessão já entra nele;
    /// com vários (ou nenhum), fica sem tenant até a escolha em <c>POST /auth/switch-tenant</c>.
    /// </summary>
    public async Task<Result<IssuedTokens>> HandleAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrEmpty(request.Password))
            return Result<IssuedTokens>.Failure("Informe e-mail e senha.", StatusCodes.Status400BadRequest);
        if (request.Password.Length > PasswordPolicy.MaximumLength)
            return Result<IssuedTokens>.Failure(AuthMessages.InvalidCredentials, StatusCodes.Status401Unauthorized);

        cancellationToken.ThrowIfCancellationRequested();
        var user = await userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null)
        {
            _timingHash ??= passwordHasher.HashPassword(TimingUser, Guid.CreateVersion7().ToString());
            passwordHasher.VerifyHashedPassword(TimingUser, _timingHash, request.Password);
            logger.LogWarning("Login recusado: e-mail não cadastrado");
            return Result<IssuedTokens>.Failure(AuthMessages.InvalidCredentials, StatusCodes.Status401Unauthorized);
        }

        var signIn = await signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (signIn.IsLockedOut)
        {
            logger.LogWarning("Login recusado: usuário {UserId} bloqueado temporariamente", user.Id);
            return Result<IssuedTokens>.Failure(AuthMessages.InvalidCredentials, StatusCodes.Status401Unauthorized);
        }
        if (!signIn.Succeeded)
        {
            logger.LogWarning("Login recusado: senha incorreta para o usuário {UserId}", user.Id);
            return Result<IssuedTokens>.Failure(AuthMessages.InvalidCredentials, StatusCodes.Status401Unauthorized);
        }
        if (!user.IsActive)
        {
            logger.LogWarning("Login recusado: usuário {UserId} inativo", user.Id);
            return Result<IssuedTokens>.Failure(AuthMessages.InvalidCredentials, StatusCodes.Status401Unauthorized);
        }

        var tenantId = await tenantAccess.ChooseForSessionAsync(user.Id, requestedTenantId: null, cancellationToken);
        logger.LogInformation("Usuário {UserId} autenticado", user.Id);
        return Result<IssuedTokens>.Success(await tokens.IssueAsync(user, tenantId));
    }
}
