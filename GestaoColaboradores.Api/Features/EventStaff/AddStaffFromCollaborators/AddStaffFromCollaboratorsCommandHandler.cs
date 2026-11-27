using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Domain.Events;
using GestaoColaboradores.Api.Features.Events.Shared;
using GestaoColaboradores.Api.Features.EventStaff.Shared;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using GestaoColaboradores.Api.Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.EventStaff.AddStaffFromCollaborators;

/// <summary>Colaboradores da base a vincular no evento.</summary>
/// <param name="CollaboratorIds">Cadastros da base (até 100 por vez).</param>
/// <param name="RoleId">Função para todos; quando vazia, usa a função de interesse de cada colaborador.</param>
public sealed record AddStaffFromCollaboratorsRequest(IReadOnlyList<Guid>? CollaboratorIds, Guid? RoleId);

/// <summary>Resultado do vínculo.</summary>
/// <param name="Added">Alocações criadas.</param>
/// <param name="Skipped">Colaboradores ignorados por já estarem no evento (mesmo CPF).</param>
public sealed record AddStaffFromCollaboratorsResponse(int Added, int Skipped);

/// <summary>
/// Vincula colaboradores da base ao evento: copia nome e CPF para novas alocações (presença pendente, sem sala)
/// e guarda a referência ao cadastro de origem.
/// </summary>
public sealed class AddStaffFromCollaboratorsCommandHandler(AppDbContext dbContext, ITenantContext tenantContext, TimeProvider clock, ILogger<AddStaffFromCollaboratorsCommandHandler> logger)
{
    /// <summary>Quantidade máxima de colaboradores por requisição.</summary>
    public const int MaxPerRequest = 100;

    /// <summary>Valida evento, função e cadastros; ignora quem já está no evento e persiste o restante em uma transação.</summary>
    public async Task<Result<AddStaffFromCollaboratorsResponse>> HandleAsync(Guid eventId, AddStaffFromCollaboratorsRequest request, CancellationToken cancellationToken)
    {
        var ids = (request.CollaboratorIds ?? []).Distinct().ToList();
        if (ids.Count == 0)
            return Result<AddStaffFromCollaboratorsResponse>.Failure("Selecione ao menos um colaborador da base.", 400);
        if (ids.Count > MaxPerRequest)
            return Result<AddStaffFromCollaboratorsResponse>.Failure($"Vincule no máximo {MaxPerRequest} colaboradores por vez.", 400);
        if (request.RoleId == Guid.Empty)
            return Result<AddStaffFromCollaboratorsResponse>.Failure("Função inválida.", 400);

        if (!await dbContext.Events.AnyAsync(e => e.Id == eventId, cancellationToken))
            return Result<AddStaffFromCollaboratorsResponse>.Failure(EventMessages.EventNotFound, 404);

        var role = await StaffAssignmentGuard.EnsureRoleExistsAsync(dbContext, request.RoleId, cancellationToken);
        if (!role.IsSuccess)
            return Result<AddStaffFromCollaboratorsResponse>.Failure(role.ErrorMessage!, role.ErrorStatusCode);

        // Só pessoas vinculadas ao tenant ativo (o vínculo é filtrado por tenant; a pessoa é global).
        var collaborators = await (
                from link in dbContext.TenantCollaborators.AsNoTracking()
                join c in dbContext.Collaborators.AsNoTracking() on link.CollaboratorId equals c.Id
                where ids.Contains(c.Id)
                select new { Id = (Guid?)c.Id, c.FullName, c.Cpf, link.PreferredRoleId })
            .ToListAsync(cancellationToken);
        // Cadastro pendente (importado) também pode ser vinculado: a alocação fica sem referência até a pessoa concluir o cadastro.
        collaborators.AddRange(await dbContext.PendingCollaborators.AsNoTracking()
            .Where(p => ids.Contains(p.Id))
            .Select(p => new { Id = (Guid?)null, p.FullName, p.Cpf, PreferredRoleId = (Guid?)null })
            .ToListAsync(cancellationToken));
        if (collaborators.Count != ids.Count)
            return Result<AddStaffFromCollaboratorsResponse>.Failure("Colaborador da base não encontrado. Atualize a lista e tente novamente.", 404);

        var cpfs = collaborators.Select(c => c.Cpf).ToList();
        var alreadyInEvent = (await dbContext.EventStaffMembers.AsNoTracking()
                .Where(s => s.EventId == eventId && cpfs.Contains(s.Cpf))
                .Select(s => s.Cpf)
                .ToListAsync(cancellationToken))
            .Select(cpf => cpf.Value)
            .ToHashSet(StringComparer.Ordinal);

        var now = clock.GetUtcNow();
        var added = 0;
        foreach (var collaborator in collaborators.Where(c => !alreadyInEvent.Contains(c.Cpf.Value)))
        {
            var data = new StaffAssignmentData(collaborator.FullName, collaborator.Cpf.Value, request.RoleId ?? collaborator.PreferredRoleId, null, null);
            var created = EventStaffMember.Create(tenantContext.RequireTenantId(), eventId, data, now, collaborator.Id);
            if (!created.IsSuccess)
                return Result<AddStaffFromCollaboratorsResponse>.Failure(created.ErrorMessage!, created.ErrorStatusCode);
            dbContext.EventStaffMembers.Add(created.Value);
            added++;
        }

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.IsUniqueConstraintViolation())
        {
            return Result<AddStaffFromCollaboratorsResponse>.Failure("Outra pessoa alocou um destes CPFs no evento agora. Atualize a lista e tente novamente.", 409);
        }

        var skipped = collaborators.Count - added;
        logger.LogInformation("{Added} colaboradores da base vinculados ao evento {EventId} ({Skipped} já estavam no evento)", added, eventId, skipped);
        return Result<AddStaffFromCollaboratorsResponse>.Success(new AddStaffFromCollaboratorsResponse(added, skipped));
    }
}
