using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Domain.Collaborators;
using GestaoColaboradores.Api.Domain.People;
using GestaoColaboradores.Api.Features.Collaborators.Shared;
using GestaoColaboradores.Api.Features.EventRegistration.Shared;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.EventRegistration.RegisterByCpf;

/// <summary>Inscrição de quem já tem cadastro.</summary>
/// <param name="Cpf">CPF com ou sem máscara.</param>
/// <param name="ConsentAccepted">Aceite do uso dos dados pela empresa do evento (obrigatório para todos, para a resposta não revelar onde a pessoa tem cadastro).</param>
/// <param name="Website">Campo-armadilha anti-robô: deve chegar vazio.</param>
public sealed record RegisterByCpfRequest(string? Cpf, bool ConsentAccepted, string? Website);

/// <summary>
/// Inscreve pelo CPF quem já tem cadastro no sistema, em qualquer empresa: quem ainda não está na base da empresa do evento entra nela
/// na mesma transação, com a mesma resposta. CPF sem cadastro responde <c>SignUpRequired</c>, sem gravar nada.
/// </summary>
public sealed class RegisterByCpfCommandHandler(
    AppDbContext dbContext, CollaboratorEnrollment enrollment, EventRegistrar registrar, ILogger<RegisterByCpfCommandHandler> logger)
{
    /// <summary>Valida link e CPF e inclui a pessoa na equipe.</summary>
    public async Task<Result<EventRegistrationResponse>> HandleAsync(string code, RegisterByCpfRequest request, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrEmpty(request.Website))
        {
            logger.LogWarning("Inscrição em evento descartada pelo campo anti-robô");
            return Success(RegistrationOutcome.Registered);
        }

        var target = await registrar.FindOpenEventAsync(code, cancellationToken);
        if (!target.IsSuccess)
            return Result<EventRegistrationResponse>.Failure(target.ErrorMessage!, target.ErrorStatusCode);
        var cpf = Cpf.Create(request.Cpf);
        if (!cpf.IsSuccess)
            return Result<EventRegistrationResponse>.Failure(cpf.ErrorMessage!, cpf.ErrorStatusCode);

        if (!request.ConsentAccepted)
            return Result<EventRegistrationResponse>.Failure(Collaborator.ConsentRequired, 400);

        var person = await enrollment.PrepareExistingAsync(cpf.Value, consentAccepted: true, cancellationToken);
        if (person is null)
            return Success(RegistrationOutcome.SignUpRequired);

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var prepared = await registrar.PrepareAsync(target.Value.Id, person.CollaboratorId, person.FullName, person.Cpf, person.RankedRoles, person.IsFavorite, cancellationToken);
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

        logger.LogInformation("Inscrição de {CollaboratorId} no evento {EventId} pelo link: {Outcome}", person.CollaboratorId, target.Value.Id, prepared.Value);
        return Success(prepared.Value);
    }

    private static Result<EventRegistrationResponse> Success(RegistrationOutcome outcome) =>
        Result<EventRegistrationResponse>.Success(EventRegistrationResponse.From(outcome));
}
