using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Domain.Collaborators;
using GestaoColaboradores.Api.Features.Collaborators.Shared;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using GestaoColaboradores.Api.Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.Collaborators.IssueSignUpLink;

/// <summary>Gera ou renova o link.</summary>
/// <param name="KeepCode">Verdadeiro renova o prazo do link atual; falso gera outro e invalida o anterior.</param>
/// <param name="ExpectedVersion">Versão do link observada pelo cliente; nula quando ainda não havia link.</param>
public sealed record IssueSignUpLinkRequest(bool KeepCode, Guid? ExpectedVersion);

/// <summary>Gera o link do cadastro público da empresa ativa ou renova o prazo do atual.</summary>
public sealed class IssueSignUpLinkCommandHandler(
    AppDbContext dbContext, ITenantContext tenantContext, TimeProvider clock, ILogger<IssueSignUpLinkCommandHandler> logger)
{
    internal const string StaleVersion = "O link foi alterado por outra pessoa. Atualize a página e tente de novo.";

    /// <summary>Aplica respeitando a versão esperada. O código nunca vai para o log.</summary>
    public async Task<Result<SignUpLinkResponse>> HandleAsync(IssueSignUpLinkRequest request, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var link = await dbContext.SignUpLinks.SingleOrDefaultAsync(cancellationToken);
        if (link is null)
        {
            if (request.KeepCode)
                return Result<SignUpLinkResponse>.Failure("A empresa ainda não tem link de cadastro. Gere um link novo.", 400);
            if (request.ExpectedVersion is not null)
                return Result<SignUpLinkResponse>.Failure(StaleVersion, 409);
            link = SignUpLink.Issue(tenantContext.RequireTenantId(), now);
            dbContext.SignUpLinks.Add(link);
        }
        else
        {
            if (request.ExpectedVersion != link.Version)
                return Result<SignUpLinkResponse>.Failure(StaleVersion, 409);
            link.Reissue(request.KeepCode, now);
        }

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result<SignUpLinkResponse>.Failure(StaleVersion, 409);
        }
        catch (DbUpdateException exception) when (exception.IsUniqueConstraintViolation())
        {
            // Duas pessoas gerando o primeiro link ao mesmo tempo: só uma grava.
            return Result<SignUpLinkResponse>.Failure(StaleVersion, 409);
        }

        logger.LogInformation("Link de cadastro da base: renovado = {Renewed}, vale até {ExpiresAt}", request.KeepCode, link.ExpiresAt);
        return Result<SignUpLinkResponse>.Success(SignUpLinkResponse.From(link, now));
    }
}
