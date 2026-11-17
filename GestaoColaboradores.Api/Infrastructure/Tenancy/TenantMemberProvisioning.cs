using System.Net.Mail;
using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Domain.Tenants;
using GestaoColaboradores.Api.Infrastructure.Identity;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Infrastructure.Tenancy;

/// <summary>Dados para incluir um usuário em um tenant.</summary>
/// <param name="Email">E-mail de acesso.</param>
/// <param name="DisplayName">Nome de exibição (usado só quando o usuário é novo).</param>
/// <param name="InitialPassword">Senha inicial com troca obrigatória (usada só quando o usuário é novo).</param>
/// <param name="Role">Papel no tenant.</param>
public sealed record NewTenantMember(string? Email, string? DisplayName, string? InitialPassword, TenantRole Role);

/// <summary>Membro incluído.</summary>
/// <param name="MembershipId">Vínculo criado.</param>
/// <param name="UserId">Usuário.</param>
/// <param name="Email">E-mail de acesso.</param>
/// <param name="Role">Papel no tenant.</param>
public sealed record ProvisionedTenantMember(Guid MembershipId, Guid UserId, string Email, TenantRole Role);

/// <summary>
/// Inclui usuário em um tenant (gestão de membros e criação de empresa pela plataforma). Usuário é global:
/// e-mail novo cria o usuário com senha inicial e troca obrigatória; e-mail já existente só ganha o vínculo, sem
/// alterar nome nem senha, e a resposta é a mesma (não revela que o e-mail tinha acesso a outra empresa).
/// Nome e senha são validados nos dois casos pelo mesmo motivo. Usuário já vinculado a este tenant responde 409.
/// A gravação do vínculo passa pelo <see cref="TenantWriteGuard"/>: o tenant precisa ser o ativo ou o liberado pela plataforma.
/// </summary>
public sealed class TenantMemberProvisioning(
    AppDbContext dbContext, UserManager<AppUser> userManager, TimeProvider clock, ILogger<TenantMemberProvisioning> logger)
{
    internal const string AlreadyMember = "Este usuário já faz parte da empresa.";

    /// <summary>Valida e grava usuário (se novo) e vínculo numa única transação.</summary>
    public async Task<Result<ProvisionedTenantMember>> AddAsync(Guid tenantId, NewTenantMember member, CancellationToken cancellationToken)
    {
        var email = member.Email?.Trim();
        var displayName = member.DisplayName?.Trim();
        if (string.IsNullOrEmpty(email) || email.Length > AppUser.EmailMaxLength || !MailAddress.TryCreate(email, out var parsed) || parsed.Address != email)
            return Result<ProvisionedTenantMember>.Failure("Informe um e-mail válido.", StatusCodes.Status400BadRequest);
        if (string.IsNullOrEmpty(displayName) || displayName.Length > AppUser.DisplayNameMaxLength)
            return Result<ProvisionedTenantMember>.Failure($"Informe o nome (até {AppUser.DisplayNameMaxLength} caracteres).", StatusCodes.Status400BadRequest);
        if (string.IsNullOrEmpty(member.InitialPassword) || member.InitialPassword.Length > PasswordPolicy.MaximumLength)
            return Result<ProvisionedTenantMember>.Failure($"Informe a senha inicial (até {PasswordPolicy.MaximumLength} caracteres).", StatusCodes.Status400BadRequest);

        var now = clock.GetUtcNow();
        var candidate = AppUser.Create(email, displayName, now);
        var passwordErrors = new List<IdentityError>();
        foreach (var validator in userManager.PasswordValidators)
            passwordErrors.AddRange((await validator.ValidateAsync(userManager, candidate, member.InitialPassword)).Errors);
        if (passwordErrors.Count > 0)
            return IdentityResult.Failed([.. passwordErrors]).ToFailure<ProvisionedTenantMember>();

        cancellationToken.ThrowIfCancellationRequested();
        // Participa da transação de quem chamou (ex.: criação de empresa) ou abre a própria.
        await using var transaction = dbContext.Database.CurrentTransaction is null
            ? await dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            var created = await userManager.CreateAsync(candidate, member.InitialPassword);
            if (!created.Succeeded)
                return created.ToFailure<ProvisionedTenantMember>();
            user = candidate;
        }
        else if (await dbContext.TenantMemberships.IgnoreQueryFilters([AppDbContext.TenantFilter])
                     .AnyAsync(m => m.TenantId == tenantId && m.UserId == user.Id, cancellationToken))
        {
            return Result<ProvisionedTenantMember>.Failure(AlreadyMember, StatusCodes.Status409Conflict);
        }

        var membership = TenantMembership.Create(tenantId, user.Id, member.Role, now);
        dbContext.TenantMemberships.Add(membership);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.IsUniqueConstraintViolation())
        {
            return Result<ProvisionedTenantMember>.Failure(AlreadyMember, StatusCodes.Status409Conflict);
        }

        if (transaction is not null)
            await transaction.CommitAsync(cancellationToken);
        logger.LogInformation("Usuário {UserId} incluído no tenant {TenantId} como {Role}", user.Id, tenantId, member.Role);
        return Result<ProvisionedTenantMember>.Success(new ProvisionedTenantMember(membership.Id, user.Id, email, member.Role));
    }
}
