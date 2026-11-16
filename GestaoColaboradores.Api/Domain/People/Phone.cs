using GestaoColaboradores.Api.Common.Results;

namespace GestaoColaboradores.Api.Domain.People;

/// <summary>
/// Telefone brasileiro com DDD (fixo com 10 dígitos ou celular/WhatsApp com 11), armazenado só com dígitos.
/// Aceita entrada com máscara e prefixo +55.
/// </summary>
public sealed record Phone
{
    /// <summary>Quantidade máxima de dígitos (DDD + celular).</summary>
    public const int MaxLength = 11;

    private Phone(string value) => Value = value;

    /// <summary>Dígitos do telefone (DDD + número).</summary>
    public string Value { get; }

    /// <summary>Cria um telefone a partir da entrada do usuário.</summary>
    public static Result<Phone> Create(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return Result<Phone>.Failure("Informe o telefone/WhatsApp com DDD.", 400);

        var hasOnlyFormatting = input.All(c => char.IsDigit(c) || c is '(' or ')' or '-' or ' ' or '+' or '.');
        var digits = new string(input.Where(char.IsDigit).ToArray());
        if (digits.Length is 12 or 13 && digits.StartsWith("55", StringComparison.Ordinal))
            digits = digits[2..];

        if (!hasOnlyFormatting || digits.Length is not (10 or MaxLength) || digits[0] == '0' || digits[1] == '0')
            return Result<Phone>.Failure("Telefone inválido. Informe DDD e número (ex.: (96) 99999-9999).", 400);
        if (digits.Length == MaxLength && digits[2] != '9')
            return Result<Phone>.Failure("Celular deve começar com 9 após o DDD.", 400);

        return Result<Phone>.Success(new Phone(digits));
    }

    /// <summary>Reidrata um valor já validado e persistido. Uso exclusivo da camada de persistência.</summary>
    public static Phone FromPersisted(string digits) => new(digits);

    /// <inheritdoc />
    public override string ToString() => Value;
}
