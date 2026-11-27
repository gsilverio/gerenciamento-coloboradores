using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Features.Collaborators.Shared;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.Collaborators.GetSignUpLink;

/// <summary>Link do cadastro público da empresa ativa (ou nenhum, se ainda não foi gerado).</summary>
public sealed class GetSignUpLinkQueryHandler(AppDbContext dbContext, TimeProvider clock)
{
    /// <summary>Consulta o link.</summary>
    public async Task<Result<SignUpLinkResponse>> HandleAsync(CancellationToken cancellationToken)
    {
        var link = await dbContext.SignUpLinks.AsNoTracking().SingleOrDefaultAsync(cancellationToken);
        return Result<SignUpLinkResponse>.Success(link is null ? SignUpLinkResponse.None : SignUpLinkResponse.From(link, clock.GetUtcNow()));
    }
}
