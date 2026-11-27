using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Domain.Collaborators;
using GestaoColaboradores.Api.Domain.Events;
using GestaoColaboradores.Api.Domain.People;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using GestaoColaboradores.Api.Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.Collaborators.Shared;

/// <summary>Pessoa resultante do autocadastro, ainda não gravada.</summary>
/// <param name="CollaboratorId">Cadastro na base global.</param>
/// <param name="FullName">Nome do cadastro (o já existente, quando houver).</param>
/// <param name="Cpf">CPF.</param>
/// <param name="RankedRoles">Funções de interesse no tenant, em ordem.</param>
/// <param name="IsFavorite">Favorita do tenant.</param>
/// <param name="AlreadyLinked">A pessoa já fazia parte da base do tenant: nada foi incluído nem alterado.</param>
/// <param name="IsNewPerson">A pessoa não existia na base global.</param>
public sealed record EnrolledCollaborator(
    Guid CollaboratorId, string FullName, Cpf Cpf, IReadOnlyList<Guid> RankedRoles, bool IsFavorite, bool AlreadyLinked, bool IsNewPerson);

/// <summary>
/// Autocadastro na base do tenant ativo, compartilhado pelo "Trabalhe Conosco" e pela inscrição em evento. A pessoa é global
/// (CPF único no sistema): CPF novo cria a pessoa e o vínculo; CPF cadastrado por outro tenant cria só o vínculo, sem alterar
/// os dados. Só prepara as inclusões no contexto: quem chama grava, na própria transação.
/// </summary>
public sealed class CollaboratorEnrollment(AppDbContext dbContext, ITenantContext tenantContext, TimeProvider clock)
{
    /// <summary>
    /// Prepara a entrada, na base do tenant, de quem já tem cadastro no sistema (busca global pelo CPF completo, só para a inscrição
    /// pelo link do evento, com o aceite da pessoa, e para a inclusão pela coordenação, sem aceite). Devolve nulo quando o CPF não tem
    /// cadastro. Vínculo novo nasce sem funções de interesse, que são do catálogo de cada tenant; os dados da pessoa não mudam.
    /// </summary>
    public async Task<EnrolledCollaborator?> PrepareExistingAsync(Cpf cpf, bool consentAccepted, CancellationToken cancellationToken)
    {
        var existing = await dbContext.Collaborators.AsNoTracking()
            .Where(c => c.Cpf == cpf)
            .Select(c => new { c.Id, c.FullName })
            .SingleOrDefaultAsync(cancellationToken);
        if (existing is null)
            return null;

        var now = clock.GetUtcNow();
        var current = await dbContext.TenantCollaborators.SingleOrDefaultAsync(l => l.CollaboratorId == existing.Id, cancellationToken);
        if (current is not null)
        {
            if (consentAccepted)
                current.AcceptConsent(now);
            return new EnrolledCollaborator(existing.Id, existing.FullName, cpf, current.RankedRoles(), current.IsFavorite, AlreadyLinked: true, IsNewPerson: false);
        }

        var tenantId = tenantContext.RequireTenantId();
        dbContext.TenantCollaborators.Add(consentAccepted
            ? TenantCollaborator.SignUp(tenantId, existing.Id, preferredRoleId: null, consentAccepted: true, now).Value
            : TenantCollaborator.AddedByCoordination(tenantId, existing.Id, now));
        await CompletePendingAsync(cpf, existing.Id, existing.FullName, now, cancellationToken);
        return new EnrolledCollaborator(existing.Id, existing.FullName, cpf, [], IsFavorite: false, AlreadyLinked: false, IsNewPerson: false);
    }

    /// <summary>Valida o formulário e prepara pessoa e vínculo.</summary>
    public async Task<Result<EnrolledCollaborator>> PrepareAsync(SignUpCollaboratorRequest request, CancellationToken cancellationToken)
    {
        var tenantId = tenantContext.RequireTenantId();
        var now = clock.GetUtcNow();
        var data = new CollaboratorData(request.FullName, request.Cpf, request.Phone, request.PreferredRoleId, request.PostalCode,
            request.Street, request.Number, request.Complement, request.District, request.City, request.State, request.Notes);
        // Valida o formulário inteiro mesmo quando a pessoa já existe: a resposta não pode depender disso.
        var created = Collaborator.SignUp(tenantId, data, request.ConsentAccepted, now);
        if (!created.IsSuccess)
            return Result<EnrolledCollaborator>.Failure(created.ErrorMessage!, created.ErrorStatusCode);

        var roleIds = new[] { request.PreferredRoleId, request.SecondRoleId, request.ThirdRoleId }.OfType<Guid>().Distinct().ToList();
        if (roleIds.Count > 0 && await dbContext.StaffRoles.CountAsync(r => roleIds.Contains(r.Id), cancellationToken) != roleIds.Count)
            return Result<EnrolledCollaborator>.Failure("Função não encontrada. Atualize a página e escolha novamente.", 400);

        var cpf = created.Value.Cpf;
        var existing = await dbContext.Collaborators.AsNoTracking()
            .Where(c => c.Cpf == cpf)
            .Select(c => new { c.Id, c.FullName })
            .SingleOrDefaultAsync(cancellationToken);
        if (existing is not null)
        {
            var current = await dbContext.TenantCollaborators.SingleOrDefaultAsync(l => l.CollaboratorId == existing.Id, cancellationToken);
            if (current is not null)
            {
                // Quem foi incluído pela coordenação e agora preenche o formulário dá o aceite que faltava.
                current.AcceptConsent(now);
                return Result<EnrolledCollaborator>.Success(
                    new EnrolledCollaborator(existing.Id, existing.FullName, cpf, current.RankedRoles(), current.IsFavorite, AlreadyLinked: true, IsNewPerson: false));
            }
        }

        var collaboratorId = existing?.Id ?? created.Value.Id;
        var link = TenantCollaborator.SignUp(tenantId, collaboratorId, request.PreferredRoleId, request.ConsentAccepted, now, request.SecondRoleId, request.ThirdRoleId);
        if (!link.IsSuccess)
            return Result<EnrolledCollaborator>.Failure(link.ErrorMessage!, link.ErrorStatusCode);

        if (existing is null)
            dbContext.Collaborators.Add(created.Value);
        dbContext.TenantCollaborators.Add(link.Value);
        await CompletePendingAsync(cpf, collaboratorId, existing?.FullName ?? created.Value.FullName, now, cancellationToken);
        return Result<EnrolledCollaborator>.Success(new EnrolledCollaborator(
            collaboratorId, existing?.FullName ?? created.Value.FullName, cpf, link.Value.RankedRoles(), IsFavorite: false, AlreadyLinked: false, IsNewPerson: existing is null));
    }

    /// <summary>
    /// Conclui o cadastro pendente importado pela empresa: as alocações que já usavam o CPF passam a apontar para a pessoa, sem mudar
    /// função, sala, presença nem alocação. Nos eventos de hoje em diante o nome passa a ser o do cadastro; eventos passados guardam
    /// o nome com que a pessoa trabalhou.
    /// </summary>
    private async Task CompletePendingAsync(Cpf cpf, Guid collaboratorId, string fullName, DateTimeOffset now, CancellationToken cancellationToken)
    {
        dbContext.PendingCollaborators.RemoveRange(await dbContext.PendingCollaborators.Where(p => p.Cpf == cpf).ToListAsync(cancellationToken));
        var today = Event.TodayAt(now);
        var allocations = await dbContext.EventStaffMembers
            .Where(s => s.Cpf == cpf && s.CollaboratorId == null)
            .Select(s => new { Allocation = s, Upcoming = dbContext.Events.Any(e => e.Id == s.EventId && e.Date >= today) })
            .ToListAsync(cancellationToken);
        foreach (var item in allocations)
            item.Allocation.LinkCollaborator(collaboratorId, item.Upcoming ? fullName : null, now);
    }
}
