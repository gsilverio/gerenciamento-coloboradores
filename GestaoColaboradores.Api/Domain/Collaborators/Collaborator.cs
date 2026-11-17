using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Common.Text;
using GestaoColaboradores.Api.Domain.People;

namespace GestaoColaboradores.Api.Domain.Collaborators;

/// <summary>
/// Pessoa da base de colaboradores, cadastrada pelo próprio interessado no "Trabalhe Conosco".
/// É **global** (CPF único no sistema todo) e compartilhada entre tenants: cada tenant só a enxerga pelo
/// <see cref="TenantCollaborator"/>, que guarda a função de interesse e o aceite dado àquele tenant.
/// Os dados pessoais pertencem ao tenant que fez o primeiro cadastro (<see cref="OwnerTenantId"/>).
/// Não pertence a nenhum evento: ao ser vinculada, seus dados são copiados para uma alocação do evento,
/// que guarda a referência a este cadastro.
/// </summary>
public sealed class Collaborator
{
    /// <summary>Mensagem quando o aceite do uso dos dados não foi marcado.</summary>
    public const string ConsentRequired = "É preciso concordar com o uso dos dados para concluir o cadastro.";

    /// <summary>Tamanho máximo do nome completo.</summary>
    public const int FullNameMaxLength = 150;

    /// <summary>Tamanho máximo da observação.</summary>
    public const int NotesMaxLength = 500;

    private Collaborator()
    {
        FullName = string.Empty;
        NormalizedName = string.Empty;
        Cpf = null!;
        Phone = null!;
        PostalCode = string.Empty;
        Street = string.Empty;
        Number = string.Empty;
        District = string.Empty;
        City = string.Empty;
        NormalizedCity = string.Empty;
        State = string.Empty;
    }

    /// <summary>Identificador (UUID v7).</summary>
    public Guid Id { get; private set; }

    /// <summary>Nome completo.</summary>
    public string FullName { get; private set; }

    /// <summary>Nome normalizado para busca.</summary>
    public string NormalizedName { get; private set; }

    /// <summary>Tenant que fez o primeiro cadastro; só ele altera os dados pessoais.</summary>
    public Guid OwnerTenantId { get; private set; }

    /// <summary>CPF (11 dígitos), único na base global.</summary>
    public Cpf Cpf { get; private set; }

    /// <summary>Telefone/WhatsApp com DDD.</summary>
    public Phone Phone { get; private set; }

    /// <summary>CEP (8 dígitos).</summary>
    public string PostalCode { get; private set; }

    /// <summary>Logradouro.</summary>
    public string Street { get; private set; }

    /// <summary>Número ("S/N" quando não houver).</summary>
    public string Number { get; private set; }

    /// <summary>Complemento.</summary>
    public string? Complement { get; private set; }

    /// <summary>Bairro.</summary>
    public string District { get; private set; }

    /// <summary>Cidade.</summary>
    public string City { get; private set; }

    /// <summary>Cidade normalizada para filtro.</summary>
    public string NormalizedCity { get; private set; }

    /// <summary>UF.</summary>
    public string State { get; private set; }

    /// <summary>Observação do próprio colaborador (experiência, disponibilidade...).</summary>
    public string? Notes { get; private set; }

    /// <summary>Token de concorrência renovado a cada alteração.</summary>
    public Guid Version { get; private set; }

    /// <summary>Instante de criação (UTC).</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Instante da última alteração (UTC).</summary>
    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>
    /// Valida o autocadastro e cria a pessoa, pertencente a <paramref name="ownerTenantId"/>. Exige o aceite do uso
    /// dos dados; a função de interesse e o aceite ficam no <see cref="TenantCollaborator"/> criado pelo handler,
    /// que também verifica a existência da função e a unicidade do CPF.
    /// </summary>
    public static Result<Collaborator> SignUp(Guid ownerTenantId, CollaboratorData data, bool consentAccepted, DateTimeOffset now)
    {
        var fullName = SearchText.CollapseSpacesOrNull(data.FullName);
        if (fullName is null)
            return Result<Collaborator>.Failure("Informe o nome completo.", 400);
        if (fullName.Length > FullNameMaxLength)
            return Result<Collaborator>.Failure($"O nome deve ter no máximo {FullNameMaxLength} caracteres.", 400);

        var cpf = Cpf.Create(data.Cpf);
        if (!cpf.IsSuccess)
            return Result<Collaborator>.Failure(cpf.ErrorMessage!, cpf.ErrorStatusCode);

        var phone = Phone.Create(data.Phone);
        if (!phone.IsSuccess)
            return Result<Collaborator>.Failure(phone.ErrorMessage!, phone.ErrorStatusCode);

        if (data.PreferredRoleId == Guid.Empty)
            return Result<Collaborator>.Failure("Função inválida.", 400);

        var address = Address.Create(data.PostalCode, data.Street, data.Number, data.Complement, data.District, data.City, data.State);
        if (!address.IsSuccess)
            return Result<Collaborator>.Failure(address.ErrorMessage!, address.ErrorStatusCode);

        var notes = string.IsNullOrWhiteSpace(data.Notes) ? null : data.Notes.Trim();
        if (notes?.Length > NotesMaxLength)
            return Result<Collaborator>.Failure($"A observação deve ter no máximo {NotesMaxLength} caracteres.", 400);

        if (!consentAccepted)
            return Result<Collaborator>.Failure(ConsentRequired, 400);
        if (ownerTenantId == Guid.Empty)
            throw new ArgumentException("Tenant obrigatório.", nameof(ownerTenantId));

        var place = address.Value;
        return Result<Collaborator>.Success(new Collaborator
        {
            Id = Guid.CreateVersion7(),
            FullName = fullName,
            NormalizedName = SearchText.Normalize(fullName),
            Cpf = cpf.Value,
            Phone = phone.Value,
            OwnerTenantId = ownerTenantId,
            PostalCode = place.PostalCode,
            Street = place.Street,
            Number = place.Number,
            Complement = place.Complement,
            District = place.District,
            City = place.City,
            NormalizedCity = place.NormalizedCity,
            State = place.State,
            Notes = notes,
            Version = Guid.CreateVersion7(),
            CreatedAt = now,
            UpdatedAt = now,
        });
    }
}

/// <summary>Dados informados no cadastro da base de colaboradores.</summary>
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
/// <param name="State">UF.</param>
/// <param name="Notes">Observação (opcional).</param>
public sealed record CollaboratorData(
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
    string? Notes);
