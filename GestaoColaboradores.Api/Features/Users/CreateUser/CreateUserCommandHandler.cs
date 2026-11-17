using System.Net.Mail;
using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;

namespace GestaoColaboradores.Api.Features.Users.CreateUser;

/// <summary>Dados do usuário a provisionar.</summary>
/// <param name="Email">E-mail de acesso (único).</param>
/// <param name="DisplayName">Nome de exibição.</param>
/// <param name="InitialPassword">Senha inicial entregue ao usuário; a troca é exigida no primeiro acesso.</param>
public sealed record CreateUserRequest(string? Email, string? DisplayName, string? InitialPassword);

/// <summary>Usuário criado.</summary>
/// <param name="Id">Identificador.</param>
/// <param name="Email">E-mail de acesso.</param>
/// <param name="DisplayName">Nome de exibição.</param>
/// <param name="MustChangePassword">Sempre verdadeiro na criação.</param>
public sealed record CreateUserResponse(Guid Id, string Email, string DisplayName, bool MustChangePassword);

/// <summary>
/// Provisiona um **administrador da plataforma** (bootstrap). Uso exclusivo do desenvolvedor, protegido pela chave de
/// provisionamento, que deve ficar vazia depois do uso. Não dá acesso a nenhum tenant: empresas e seus usuários são
/// criados pelas rotas de plataforma e de membros do tenant.
/// </summary>
public sealed class CreateUserCommandHandler(UserManager<AppUser> userManager, TimeProvider clock, ILogger<CreateUserCommandHandler> logger)
{
    /// <summary>Valida os dados, aplica a política de senha e grava o usuário.</summary>
    public async Task<Result<CreateUserResponse>> HandleAsync(CreateUserRequest request, CancellationToken cancellationToken)
    {
        var email = request.Email?.Trim();
        var displayName = request.DisplayName?.Trim();
        if (string.IsNullOrEmpty(email) || email.Length > AppUser.EmailMaxLength || !MailAddress.TryCreate(email, out var parsed) || parsed.Address != email)
            return Result<CreateUserResponse>.Failure("Informe um e-mail válido.", StatusCodes.Status400BadRequest);
        if (string.IsNullOrEmpty(displayName) || displayName.Length > AppUser.DisplayNameMaxLength)
            return Result<CreateUserResponse>.Failure($"Informe o nome (até {AppUser.DisplayNameMaxLength} caracteres).", StatusCodes.Status400BadRequest);
        if (string.IsNullOrEmpty(request.InitialPassword) || request.InitialPassword.Length > PasswordPolicy.MaximumLength)
            return Result<CreateUserResponse>.Failure($"Informe a senha inicial (até {PasswordPolicy.MaximumLength} caracteres).", StatusCodes.Status400BadRequest);

        cancellationToken.ThrowIfCancellationRequested();
        var now = clock.GetUtcNow();
        var user = AppUser.Create(email, displayName, now);
        user.GrantPlatformAdmin();
        var created = await userManager.CreateAsync(user, request.InitialPassword);
        if (!created.Succeeded)
        {
            var duplicate = created.Errors.Any(e => e.Code is nameof(IdentityErrorDescriber.DuplicateEmail) or nameof(IdentityErrorDescriber.DuplicateUserName));
            return created.ToFailure<CreateUserResponse>(duplicate ? StatusCodes.Status409Conflict : StatusCodes.Status400BadRequest);
        }

        logger.LogInformation("Administrador da plataforma {UserId} provisionado", user.Id);
        return Result<CreateUserResponse>.Success(new CreateUserResponse(user.Id, email, displayName, user.MustChangePassword));
    }
}
