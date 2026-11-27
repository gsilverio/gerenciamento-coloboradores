namespace GestaoColaboradores.Api.Features.Collaborators.Shared;

/// <summary>Autocadastro na base de colaboradores ("Trabalhe Conosco").</summary>
/// <param name="FullName">Nome completo.</param>
/// <param name="Cpf">CPF com ou sem máscara.</param>
/// <param name="Phone">Telefone/WhatsApp com DDD.</param>
/// <param name="PreferredRoleId">1ª opção de função (opcional).</param>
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
/// <param name="SecondRoleId">2ª opção de função (opcional).</param>
/// <param name="ThirdRoleId">3ª opção de função (opcional).</param>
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
    string? Website,
    Guid? SecondRoleId = null,
    Guid? ThirdRoleId = null);
