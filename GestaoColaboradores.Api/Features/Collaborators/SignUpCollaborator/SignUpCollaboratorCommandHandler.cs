using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Features.Collaborators.Shared;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.Collaborators.SignUpCollaborator;

/// <summary>
/// Registra o autocadastro na base de colaboradores do tenant ativo (regras em <see cref="CollaboratorEnrollment"/>);
/// CPF já vinculado a este tenant responde 409.
/// </summary>
public sealed class SignUpCollaboratorCommandHandler(
    AppDbContext dbContext, CollaboratorEnrollment enrollment, TimeProvider clock, ILogger<SignUpCollaboratorCommandHandler> logger)
{
    internal const string Expired = "Este link de cadastro expirou. Peça um link novo à coordenação.";
    internal const string DuplicateCpf = "Este CPF já está cadastrado na nossa base. Para atualizar seus dados, procure a coordenação.";

    /// <summary>
    /// Confere o prazo do link, valida função e CPF e persiste. Envio com o campo-armadilha preenchido é descartado
    /// com a mesma resposta de sucesso, para não orientar o robô.
    /// </summary>
    public async Task<Result<Unit>> HandleAsync(string code, SignUpCollaboratorRequest request, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrEmpty(request.Website))
        {
            logger.LogWarning("Autocadastro descartado pelo campo anti-robô");
            return Result<Unit>.Success(Unit.Value);
        }
        var expiresAt = await dbContext.SignUpLinks.AsNoTracking().Where(l => l.Code == code).Select(l => l.ExpiresAt).SingleAsync(cancellationToken);
        if (clock.GetUtcNow() >= expiresAt)
            return Result<Unit>.Failure(Expired, 409);

        var enrolled = await enrollment.PrepareAsync(request, cancellationToken);
        if (!enrolled.IsSuccess)
            return Result<Unit>.Failure(enrolled.ErrorMessage!, enrolled.ErrorStatusCode);
        if (enrolled.Value.AlreadyLinked && !dbContext.ChangeTracker.HasChanges())
            return Result<Unit>.Failure(DuplicateCpf, 409);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result<Unit>.Failure("Não foi possível concluir o cadastro agora. Tente novamente.", 409);
        }
        catch (DbUpdateException exception) when (exception.IsUniqueConstraintViolation())
        {
            return Result<Unit>.Failure(DuplicateCpf, 409);
        }

        if (enrolled.Value.IsNewPerson)
            logger.LogInformation("Colaborador {CollaboratorId} cadastrado na base", enrolled.Value.CollaboratorId);
        else
            logger.LogInformation("Colaborador {CollaboratorId} da base global vinculado à empresa", enrolled.Value.CollaboratorId);
        return Result<Unit>.Success(Unit.Value);
    }
}
