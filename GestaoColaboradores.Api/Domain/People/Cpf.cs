using GestaoColaboradores.Api.Common.Results;

namespace GestaoColaboradores.Api.Domain.People;

/// <summary>
/// CPF válido, armazenado somente com os 11 dígitos (sem máscara).
/// Aceita entrada com ou sem pontuação e valida os dígitos verificadores.
/// </summary>
public sealed record Cpf
{
    /// <summary>Quantidade de dígitos do CPF.</summary>
    public const int Length = 11;

    private Cpf(string value) => Value = value;

    /// <summary>Os 11 dígitos do CPF.</summary>
    public string Value { get; }

    /// <summary>Cria um CPF a partir da entrada do usuário (com ou sem máscara).</summary>
    public static Result<Cpf> Create(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return Result<Cpf>.Failure("Informe o CPF.", 400);

        var digits = new string(input.Where(char.IsDigit).ToArray());
        var hasOnlyFormatting = input.All(c => char.IsDigit(c) || c is '.' or '-' or ' ');
        if (!hasOnlyFormatting || digits.Length != Length)
            return Result<Cpf>.Failure("CPF deve conter 11 dígitos.", 400);
        if (digits.Distinct().Count() == 1 || !HasValidCheckDigits(digits))
            return Result<Cpf>.Failure("CPF inválido.", 400);

        return Result<Cpf>.Success(new Cpf(digits));
    }

    /// <summary>Reidrata um valor já validado e persistido. Uso exclusivo da camada de persistência.</summary>
    public static Cpf FromPersisted(string digits) => new(digits);

    /// <inheritdoc />
    public override string ToString() => Value;

    private static bool HasValidCheckDigits(string digits)
    {
        static int CheckDigit(string source, int length)
        {
            var sum = 0;
            for (var i = 0; i < length; i++)
                sum += (source[i] - '0') * (length + 1 - i);
            var remainder = sum % 11;
            return remainder < 2 ? 0 : 11 - remainder;
        }

        return CheckDigit(digits, 9) == digits[9] - '0' && CheckDigit(digits, 10) == digits[10] - '0';
    }
}
