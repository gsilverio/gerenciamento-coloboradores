using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Domain.Collaborators;
using GestaoColaboradores.Api.Domain.Events;
using GestaoColaboradores.Api.Domain.People;
using GestaoColaboradores.Api.Features.Collaborators.Shared;
using GestaoColaboradores.Api.Features.Events.Shared;
using GestaoColaboradores.Api.Features.EventStaff.Shared;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using GestaoColaboradores.Api.Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.EventStaff.AddEventStaffMember;

/// <summary>Dados para alocar um colaborador no evento.</summary>
/// <param name="FullName">Nome completo; só é usado (e obrigatório) quando o CPF não está na base da empresa.</param>
/// <param name="Cpf">CPF com ou sem máscara.</param>
/// <param name="RoleId">Função do catálogo.</param>
/// <param name="Room">Sala (opcional).</param>
/// <param name="Notes">Observação.</param>
public sealed record AddEventStaffMemberRequest(string? FullName, string? Cpf, Guid? RoleId, string? Room, string? Notes);

/// <summary>
/// Aloca no evento, com presença pendente, a pessoa do CPF, procurada em todo o sistema. Quem tem cadastro (em qualquer empresa) entra
/// com o nome e a referência dele, e na base desta empresa se ainda não estiver (sem aceite: contato oculto até a pessoa aceitar);
/// quem não tem entra também na base, como cadastro pendente. Tudo na mesma transação.
/// </summary>
public sealed class AddEventStaffMemberCommandHandler(
    AppDbContext dbContext, CollaboratorEnrollment enrollment, ITenantContext tenantContext, TimeProvider clock, ILogger<AddEventStaffMemberCommandHandler> logger)
{
    /// <summary>Valida dados, função e unicidade do CPF no evento e persiste.</summary>
    public async Task<Result<EventStaffMemberResponse>> HandleAsync(Guid eventId, AddEventStaffMemberRequest request, CancellationToken cancellationToken)
    {
        if (!await dbContext.Events.AnyAsync(e => e.Id == eventId, cancellationToken))
            return Result<EventStaffMemberResponse>.Failure(EventMessages.EventNotFound, 404);

        var data = StaffAssignmentGuard.ToData(request.FullName, request.Cpf, request.RoleId, request.Room, request.Notes);
        if (!data.IsSuccess)
            return Result<EventStaffMemberResponse>.Failure(data.ErrorMessage!, data.ErrorStatusCode);

        var cpf = Cpf.Create(request.Cpf);
        if (!cpf.IsSuccess)
            return Result<EventStaffMemberResponse>.Failure(cpf.ErrorMessage!, cpf.ErrorStatusCode);
        var cpfValue = cpf.Value;

        var tenantId = tenantContext.RequireTenantId();
        var now = clock.GetUtcNow();
        if (await dbContext.EventStaffMembers.AnyAsync(s => s.EventId == eventId && s.Cpf == cpfValue, cancellationToken))
            return Result<EventStaffMemberResponse>.Failure(StaffAssignmentGuard.DuplicateCpf, 409);

        var person = await enrollment.PrepareExistingAsync(cpfValue, consentAccepted: false, cancellationToken);
        var fullName = person?.FullName
            ?? await dbContext.PendingCollaborators.AsNoTracking().Where(p => p.Cpf == cpfValue).Select(p => p.FullName).SingleOrDefaultAsync(cancellationToken);
        var isNew = fullName is null;

        var created = EventStaffMember.Create(tenantId, eventId, data.Value with { FullName = fullName ?? request.FullName }, now, person?.CollaboratorId);
        if (!created.IsSuccess)
            return Result<EventStaffMemberResponse>.Failure(created.ErrorMessage!, created.ErrorStatusCode);

        var member = created.Value;
        var role = await StaffAssignmentGuard.EnsureRoleExistsAsync(dbContext, member.RoleId, cancellationToken);
        if (!role.IsSuccess)
            return Result<EventStaffMemberResponse>.Failure(role.ErrorMessage!, role.ErrorStatusCode);

        if (isNew)
        {
            var pending = PendingCollaborator.Create(tenantId, request.FullName, request.Cpf, now);
            if (!pending.IsSuccess)
                return Result<EventStaffMemberResponse>.Failure(pending.ErrorMessage!, pending.ErrorStatusCode);
            dbContext.PendingCollaborators.Add(pending.Value);
        }

        dbContext.EventStaffMembers.Add(member);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.IsUniqueConstraintViolation())
        {
            return Result<EventStaffMemberResponse>.Failure("Este CPF acabou de ser incluído por outra pessoa. Confira a lista e tente novamente.", 409);
        }

        logger.LogInformation("Colaborador {StaffMemberId} alocado no evento {EventId}", member.Id, eventId);
        var response = await EventStaffMemberResponse.FindAsync(dbContext, eventId, member.Id, cancellationToken);
        return Result<EventStaffMemberResponse>.Success(response!);
    }
}
