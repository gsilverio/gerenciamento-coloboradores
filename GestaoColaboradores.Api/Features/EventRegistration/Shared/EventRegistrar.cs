using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Domain.Events;
using GestaoColaboradores.Api.Domain.People;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using GestaoColaboradores.Api.Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.EventRegistration.Shared;

/// <summary>Resultado de uma tentativa de inscrição pelo link.</summary>
public enum RegistrationOutcome
{
    /// <summary>Pessoa incluída na equipe do evento.</summary>
    Registered,

    /// <summary>Pessoa já estava na equipe do evento.</summary>
    AlreadyRegistered,

    /// <summary>CPF fora da base da empresa: é preciso preencher o cadastro completo.</summary>
    SignUpRequired,
}

/// <summary>Situação pública do link de inscrição.</summary>
public enum EventLinkStatus
{
    /// <summary>Aceita inscrições.</summary>
    Open,

    /// <summary>Passou do prazo; a coordenação pode gerar ou renovar.</summary>
    Expired,

    /// <summary>Encerrado pela coordenação ou porque a data do evento passou.</summary>
    Closed,
}

/// <summary>Resposta da inscrição; nunca traz dados da pessoa.</summary>
/// <param name="Status"><c>Registered</c>, <c>AlreadyRegistered</c> ou <c>SignUpRequired</c>.</param>
public sealed record EventRegistrationResponse(string Status)
{
    internal static EventRegistrationResponse From(RegistrationOutcome outcome) => new(outcome.ToString());
}

/// <summary>Regras comuns da inscrição pública: evento do código e inclusão da pessoa na equipe. Quem chama grava.</summary>
public sealed class EventRegistrar(AppDbContext dbContext, EventVacancies vacancies, ITenantContext tenantContext, TimeProvider clock)
{
    internal const string LinkNotFound = "Link de inscrição não encontrado. Confira o endereço recebido.";
    internal const string Expired = "Este link de inscrição expirou. Peça um novo à coordenação.";
    internal const string Closed = "As inscrições para este evento estão encerradas.";
    internal const string Retry = "Não foi possível concluir a inscrição agora. Tente novamente.";

    /// <summary>Evento do código na empresa do slug, desde que aceite inscrições (404 ou 409).</summary>
    public async Task<Result<Event>> FindOpenEventAsync(string code, CancellationToken cancellationToken)
    {
        var entity = await dbContext.Events.AsNoTracking().SingleOrDefaultAsync(e => e.RegistrationCode == code, cancellationToken);
        if (entity is null)
            return Result<Event>.Failure(LinkNotFound, 404);
        var now = clock.GetUtcNow();
        if (entity.AcceptsRegistrationsAt(now))
            return Result<Event>.Success(entity);
        return Result<Event>.Failure(StatusAt(entity, now) == EventLinkStatus.Expired ? Expired : Closed, 409);
    }

    /// <summary>Situação pública do link: encerrado pela coordenação ou pela data prevalece sobre expirado.</summary>
    internal static EventLinkStatus StatusAt(Event entity, DateTimeOffset now) =>
        entity.AcceptsRegistrationsAt(now) ? EventLinkStatus.Open
        : entity.RegistrationsEnabled && !entity.IsPastAt(now) ? EventLinkStatus.Expired
        : EventLinkStatus.Closed;

    /// <summary>
    /// Prepara a inclusão na equipe; exige transação aberta. Favorito ocupa a primeira vaga aberta entre as suas funções de interesse
    /// e já fica alocado; os demais (e o favorito sem vaga) entram sem função, para a coordenação decidir: a função exercida no evento
    /// é independente das funções de interesse, que continuam visíveis pela referência ao cadastro. CPF que já está no evento
    /// não é duplicado nem alterado: pré-cadastro sem referência apenas passa a apontar para o cadastro da base.
    /// </summary>
    public async Task<Result<RegistrationOutcome>> PrepareAsync(
        Guid eventId, Guid collaboratorId, string fullName, Cpf cpf, IReadOnlyList<Guid> rankedRoles, bool isFavorite, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        if (isFavorite)
            await dbContext.LockEventAsync(eventId, cancellationToken);
        var existing = await dbContext.EventStaffMembers.SingleOrDefaultAsync(s => s.EventId == eventId && s.Cpf == cpf, cancellationToken);
        if (existing is not null)
        {
            if (existing.CollaboratorId is null)
                existing.LinkCollaborator(collaboratorId, now);
            return Result<RegistrationOutcome>.Success(RegistrationOutcome.AlreadyRegistered);
        }

        var vacancy = isFavorite ? await vacancies.FindAsync(eventId, rankedRoles, cancellationToken) : null;
        var created = EventStaffMember.Create(tenantContext.RequireTenantId(), eventId,
            new StaffAssignmentData(fullName, cpf.Value, vacancy?.RoleId, vacancy?.Room, null), now, collaboratorId);
        if (!created.IsSuccess)
            return Result<RegistrationOutcome>.Failure(created.ErrorMessage!, created.ErrorStatusCode);
        if (vacancy is not null)
            created.Value.RegisterAllocation(true, now);
        dbContext.EventStaffMembers.Add(created.Value);
        return Result<RegistrationOutcome>.Success(RegistrationOutcome.Registered);
    }
}
