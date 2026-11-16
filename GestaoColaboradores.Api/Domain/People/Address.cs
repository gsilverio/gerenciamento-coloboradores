using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Common.Text;

namespace GestaoColaboradores.Api.Domain.People;

/// <summary>
/// Endereço residencial estruturado. O CEP e a cidade normalizada permitem, futuramente, sugerir colaboradores
/// mais próximos do local do evento. Valores sempre validados e com espaços colapsados.
/// </summary>
public sealed record Address
{
    /// <summary>Dígitos do CEP.</summary>
    public const int PostalCodeLength = 8;

    /// <summary>Tamanho máximo do logradouro.</summary>
    public const int StreetMaxLength = 150;

    /// <summary>Tamanho máximo do número ("S/N" é aceito).</summary>
    public const int NumberMaxLength = 10;

    /// <summary>Tamanho máximo do complemento.</summary>
    public const int ComplementMaxLength = 80;

    /// <summary>Tamanho máximo do bairro.</summary>
    public const int DistrictMaxLength = 80;

    /// <summary>Tamanho máximo da cidade.</summary>
    public const int CityMaxLength = 80;

    /// <summary>Sigla da UF.</summary>
    public const int StateLength = 2;

    /// <summary>Siglas válidas das unidades federativas.</summary>
    public static readonly IReadOnlySet<string> States = new HashSet<string>(StringComparer.Ordinal)
    {
        "AC", "AL", "AM", "AP", "BA", "CE", "DF", "ES", "GO", "MA", "MG", "MS", "MT", "PA",
        "PB", "PE", "PI", "PR", "RJ", "RN", "RO", "RR", "RS", "SC", "SE", "SP", "TO",
    };

    private Address(string postalCode, string street, string number, string? complement, string district, string city, string state)
    {
        PostalCode = postalCode;
        Street = street;
        Number = number;
        Complement = complement;
        District = district;
        City = city;
        NormalizedCity = SearchText.Normalize(city);
        State = state;
    }

    /// <summary>CEP (8 dígitos, sem máscara).</summary>
    public string PostalCode { get; }

    /// <summary>Logradouro.</summary>
    public string Street { get; }

    /// <summary>Número ("S/N" quando não houver).</summary>
    public string Number { get; }

    /// <summary>Complemento, quando houver.</summary>
    public string? Complement { get; }

    /// <summary>Bairro.</summary>
    public string District { get; }

    /// <summary>Cidade.</summary>
    public string City { get; }

    /// <summary>Cidade normalizada, usada em filtros.</summary>
    public string NormalizedCity { get; }

    /// <summary>UF (sigla em maiúsculas).</summary>
    public string State { get; }

    /// <summary>Valida e monta o endereço.</summary>
    public static Result<Address> Create(string? postalCode, string? street, string? number, string? complement, string? district, string? city, string? state)
    {
        if (string.IsNullOrWhiteSpace(postalCode))
            return Result<Address>.Failure("Informe o CEP.", 400);
        var cepDigits = new string(postalCode.Where(char.IsDigit).ToArray());
        if (!postalCode.All(c => char.IsDigit(c) || c is '-' or '.' or ' ') || cepDigits.Length != PostalCodeLength)
            return Result<Address>.Failure("CEP deve conter 8 dígitos.", 400);

        var cleanStreet = Required(street, "Informe o logradouro (rua, avenida...).", StreetMaxLength, "O logradouro", out var error);
        if (error is not null)
            return Result<Address>.Failure(error, 400);
        var cleanNumber = Required(number, "Informe o número (ou S/N).", NumberMaxLength, "O número", out error);
        if (error is not null)
            return Result<Address>.Failure(error, 400);
        var cleanDistrict = Required(district, "Informe o bairro.", DistrictMaxLength, "O bairro", out error);
        if (error is not null)
            return Result<Address>.Failure(error, 400);
        var cleanCity = Required(city, "Informe a cidade.", CityMaxLength, "A cidade", out error);
        if (error is not null)
            return Result<Address>.Failure(error, 400);

        var cleanComplement = SearchText.CollapseSpacesOrNull(complement);
        if (cleanComplement?.Length > ComplementMaxLength)
            return Result<Address>.Failure($"O complemento deve ter no máximo {ComplementMaxLength} caracteres.", 400);

        var uf = state?.Trim().ToUpperInvariant();
        if (string.IsNullOrEmpty(uf))
            return Result<Address>.Failure("Informe a UF.", 400);
        if (!States.Contains(uf))
            return Result<Address>.Failure("UF inválida.", 400);

        return Result<Address>.Success(new Address(cepDigits, cleanStreet!, cleanNumber!, cleanComplement, cleanDistrict!, cleanCity!, uf));
    }

    private static string? Required(string? value, string emptyMessage, int maxLength, string label, out string? error)
    {
        var clean = SearchText.CollapseSpacesOrNull(value);
        error = clean is null
            ? emptyMessage
            : clean.Length > maxLength ? $"{label} deve ter no máximo {maxLength} caracteres." : null;
        return clean;
    }
}
