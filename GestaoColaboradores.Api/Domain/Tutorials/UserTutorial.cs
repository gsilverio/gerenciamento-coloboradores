namespace GestaoColaboradores.Api.Domain.Tutorials;

/// <summary>
/// Tutorial que o usuário já viu (concluiu ou dispensou) e que não abre mais sozinho. É do usuário, que é global:
/// vale em todas as empresas e navegadores. Chave: usuário e tutorial.
/// </summary>
public sealed class UserTutorial
{
    private UserTutorial()
    {
    }

    /// <summary>Usuário (identidade da infraestrutura).</summary>
    public Guid UserId { get; private set; }

    /// <summary>Tutorial visto.</summary>
    public Tutorial Tutorial { get; private set; }

    /// <summary>Instante em que foi concluído ou dispensado pela primeira vez (UTC).</summary>
    public DateTimeOffset CompletedAt { get; private set; }

    /// <summary>Registra o tutorial como visto. A unicidade (usuário, tutorial) é garantida pela chave.</summary>
    public static UserTutorial Create(Guid userId, Tutorial tutorial, DateTimeOffset now)
    {
        if (userId == Guid.Empty)
            throw new ArgumentException("Usuário obrigatório.", nameof(userId));

        return new UserTutorial { UserId = userId, Tutorial = tutorial, CompletedAt = now };
    }
}
