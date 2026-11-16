using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Domain.Collaborators;
using GestaoColaboradores.Api.Infrastructure.Persistence;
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

/// <summary>Registra o autocadastro na base de colaboradores.</summary>
public sealed class SignUpCollaboratorCommandHandler(AppDbContext dbContext, TimeProvider clock, ILogger<SignUpCollaboratorCommandHandler> logger)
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

        var data = new CollaboratorData(request.FullName, request.Cpf, request.Phone, request.PreferredRoleId, request.PostalCode,
            request.Street, request.Number, request.Complement, request.District, request.City, request.State, request.Notes);
        var created = Collaborator.SignUp(data, request.ConsentAccepted, clock.GetUtcNow());
        if (!created.IsSuccess)
            return Result<Unit>.Failure(created.ErrorMessage!, created.ErrorStatusCode);

        var collaborator = created.Value;
        if (collaborator.PreferredRoleId is { } roleId && !await dbContext.StaffRoles.AnyAsync(r => r.Id == roleId, cancellationToken))
            return Result<Unit>.Failure("Função não encontrada. Atualize a página e escolha novamente.", 400);

        var cpf = collaborator.Cpf;
        if (await dbContext.Collaborators.AnyAsync(c => c.Cpf == cpf, cancellationToken))
            return Result<Unit>.Failure(DuplicateCpf, 409);

        dbContext.Collaborators.Add(collaborator);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.IsUniqueConstraintViolation())
        {
            return Result<Unit>.Failure(DuplicateCpf, 409);
        }

        logger.LogInformation("Colaborador {CollaboratorId} cadastrado na base", collaborator.Id);
        return Result<Unit>.Success(Unit.Value);
    }
}
