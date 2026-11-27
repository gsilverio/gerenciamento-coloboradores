namespace GestaoColaboradores.Api.Features.Collaborators.Shared;

/// <summary>Função de interesse.</summary>
/// <param name="Id">Função do catálogo.</param>
/// <param name="Name">Nome atual.</param>
public sealed record RoleOptionResponse(Guid Id, string Name)
{
    /// <summary>
    /// Monta as opções em ordem, ignorando as vazias. Avaliado no cliente, na projeção final das consultas.
    /// </summary>
    internal static IReadOnlyList<RoleOptionResponse> Ranked(
        Guid? firstId, string? firstName, Guid? secondId, string? secondName, Guid? thirdId, string? thirdName)
    {
        var options = new List<RoleOptionResponse>();
        Add(firstId, firstName);
        Add(secondId, secondName);
        Add(thirdId, thirdName);
        return options;

        void Add(Guid? id, string? name)
        {
            if (id is { } roleId && name is not null)
                options.Add(new RoleOptionResponse(roleId, name));
        }
    }
}
