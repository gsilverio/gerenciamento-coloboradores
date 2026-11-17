using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Domain.Collaborators;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using GestaoColaboradores.Api.Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.Collaborators.SignUpCollaborator;

/// <summary>Autocadastro na base de colaboradores ("Trabalhe Conosco").</summary>
/// <param name="FullName">Nome completo.</param>
/// <param name="Cpf">CPF com ou sem máscara.</param>
/// <param name="Phone">Telefone/WhatsApp com DDD.</param>
/// <param name="PreferredRoleId">Função de interesse (opcional).</param>
/// <param name="PostalCode">CEP.</param>
/// <param name="Street">Logradouro.</param>
/// <param name="Number">Número ou "S/N".</param>
/// <param name="Complement">Complemento (opcional).</param>
/// <param name="District">Bairro.</param>
/// <param name="City">Cidade.</param>
/// <param name="State">UF (sigla).</param>
/// <param name="Notes">Observação (opcional).</param>
/// <param name="ConsentAccepted">Aceite do uso dos dados para convocação (obrigatório).</param>
/// <param name="Website">Campo-armadilha anti-robô: fica oculto no formulário e deve chegar vazio.</param>
public sealed record SignUpCollaboratorRequest(
    string? FullName,
    string? Cpf,
    string? Phone,
    Guid? PreferredRoleId,
    string? PostalCode,
    string? Street,
    string? Number,
    string? Complement,
    string? District,
    string? City,
    string? State,
    string? Notes,
    bool ConsentAccepted,
    string? Website);

/// <summary>
/// Registra o autocadastro na base de colaboradores do tenant ativo. A pessoa é global (CPF único no sistema):
/// CPF novo cria a pessoa e o vínculo; CPF já cadastrado por outro tenant cria só o vínculo, sem alterar os dados
/// da pessoa e com a mesma resposta de um cadastro novo (o tenant não descobre a existência em outro);
/// CPF já vinculado a este tenant responde 409.
/// </summary>
public sealed class SignUpCollaboratorCommandHandler(
    AppDbContext dbContext, ITenantContext tenantContext, TimeProvider clock, ILogger<SignUpCollaboratorCommandHandler> logger)
{
    internal const string DuplicateCpf = "Este CPF já está cadastrado na nossa base. Para atualizar seus dados, procure a coordenação.";

    /// <summary>
    /// Valida, confere função e CPF e persiste. Envio com o campo-armadilha preenchido é descartado
    /// com a mesma resposta de sucesso, para não orientar o robô.
    /// </summary>
    public async Task<Result<Unit>> HandleAsync(SignUpCollaboratorRequest request, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrEmpty(request.Website))
        {
            logger.LogWarning("Autocadastro descartado pelo campo anti-robô");
            return Result<Unit>.Success(Unit.Value);
        }

        var tenantId = tenantContext.RequireTenantId();
        var now = clock.GetUtcNow();
        var data = new CollaboratorData(request.FullName, request.Cpf, request.Phone, request.PreferredRoleId, request.PostalCode,
            request.Street, request.Number, request.Complement, request.District, request.City, request.State, request.Notes);
        // Valida o formulário inteiro mesmo quando a pessoa já existe: a resposta não pode depender disso.
        var created = Collaborator.SignUp(tenantId, data, request.ConsentAccepted, now);
        if (!created.IsSuccess)
            return Result<Unit>.Failure(created.ErrorMessage!, created.ErrorStatusCode);

        if (request.PreferredRoleId is { } roleId && !await dbContext.StaffRoles.AnyAsync(r => r.Id == roleId, cancellationToken))
            return Result<Unit>.Failure("Função não encontrada. Atualize a página e escolha novamente.", 400);

        var cpf = created.Value.Cpf;
        var existingId = await dbContext.Collaborators.Where(c => c.Cpf == cpf).Select(c => (Guid?)c.Id).SingleOrDefaultAsync(cancellationToken);
        if (existingId is { } id && await dbContext.TenantCollaborators.AnyAsync(link => link.CollaboratorId == id, cancellationToken))
            return Result<Unit>.Failure(DuplicateCpf, 409);

        var collaboratorId = existingId ?? created.Value.Id;
        var link = TenantCollaborator.SignUp(tenantId, collaboratorId, request.PreferredRoleId, request.ConsentAccepted, now);
        if (!link.IsSuccess)
            return Result<Unit>.Failure(link.ErrorMessage!, link.ErrorStatusCode);

        if (existingId is null)
            dbContext.Collaborators.Add(created.Value);
        dbContext.TenantCollaborators.Add(link.Value);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.IsUniqueConstraintViolation())
        {
            return Result<Unit>.Failure(DuplicateCpf, 409);
        }

        if (existingId is null)
            logger.LogInformation("Colaborador {CollaboratorId} cadastrado na base", collaboratorId);
        else
            logger.LogInformation("Colaborador {CollaboratorId} da base global vinculado ao tenant {TenantId}", collaboratorId, tenantId);
        return Result<Unit>.Success(Unit.Value);
    }
}
