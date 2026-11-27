using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Features.Collaborators.Shared;
using GestaoColaboradores.Api.Features.EventRegistration.Shared;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.EventRegistration.RegisterWithSignUp;

/// <summary>
/// Cadastra a pessoa na base da empresa e a inclui na equipe do evento, em uma única transação. CPF que já está na base
/// não é alterado: a pessoa só é inscrita, com os dados e a função que já tinha.
/// </summary>
public sealed class RegisterWithSignUpCommandHandler(
    AppDbContext dbContext, CollaboratorEnrollment enrollment, EventRegistrar registrar, ILogger<RegisterWithSignUpCommandHandler> logger)
{
    /// <summary>Valida link e formulário e grava cadastro e inscrição.</summary>
    public async Task<Result<EventRegistrationResponse>> HandleAsync(string code, SignUpCollaboratorRequest request, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrEmpty(request.Website))
        {
            logger.LogWarning("Inscrição em evento descartada pelo campo anti-robô");
            return Result<EventRegistrationResponse>.Success(EventRegistrationResponse.From(RegistrationOutcome.Registered));
        }

        var target = await registrar.FindOpenEventAsync(code, cancellationToken);
        if (!target.IsSuccess)
            return Result<EventRegistrationResponse>.Failure(target.ErrorMessage!, target.ErrorStatusCode);
        var enrolled = await enrollment.PrepareAsync(request, cancellationToken);
        if (!enrolled.IsSuccess)
            return Result<EventRegistrationResponse>.Failure(enrolled.ErrorMessage!, enrolled.ErrorStatusCode);

        var person = enrolled.Value;
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var prepared = await registrar.PrepareAsync(
            target.Value.Id, person.CollaboratorId, person.FullName, person.Cpf, person.RankedRoles, person.IsFavorite, cancellationToken);
        if (!prepared.IsSuccess)
            return Result<EventRegistrationResponse>.Failure(prepared.ErrorMessage!, prepared.ErrorStatusCode);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception is DbUpdateConcurrencyException || exception.IsUniqueConstraintViolation())
        {
            return Result<EventRegistrationResponse>.Failure(EventRegistrar.Retry, 409);
        }

        logger.LogInformation("Inscrição com cadastro de {CollaboratorId} no evento {EventId} pelo link: {Outcome}",
            person.CollaboratorId, target.Value.Id, prepared.Value);
        return Result<EventRegistrationResponse>.Success(EventRegistrationResponse.From(prepared.Value));
    }
}
