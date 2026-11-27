using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Domain.Tenants;

namespace GestaoColaboradores.Api.Domain.Events;

/// <summary>Vagas de uma função do evento que não pertence a nenhuma sala (ex.: Volante). Uma linha por função.</summary>
public sealed class EventPosition : ITenantOwned
{
    /// <summary>Máximo de vagas por função.</summary>
    public const int MaxQuantity = 500;

    private EventPosition()
    {
    }

    /// <summary>Identificador (UUID v7).</summary>
    public Guid Id { get; private set; }

    /// <inheritdoc />
    public Guid TenantId { get; private set; }

    /// <summary>Evento.</summary>
    public Guid EventId { get; private set; }

    /// <summary>Função do catálogo.</summary>
    public Guid RoleId { get; private set; }

    /// <summary>Quantidade de vagas.</summary>
    public int Quantity { get; private set; }

    /// <summary>Cria as vagas de uma função; a existência da função e a unicidade são verificadas pelo handler.</summary>
    public static Result<EventPosition> Create(Guid tenantId, Guid eventId, Guid roleId, int quantity)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant obrigatório.", nameof(tenantId));
        var position = new EventPosition { Id = Guid.CreateVersion7(), TenantId = tenantId, EventId = eventId, RoleId = roleId };
        var changed = position.ChangeQuantity(quantity);
        return changed.IsSuccess ? Result<EventPosition>.Success(position) : Result<EventPosition>.Failure(changed.ErrorMessage!, changed.ErrorStatusCode);
    }

    /// <summary>Altera a quantidade.</summary>
    public Result<Unit> ChangeQuantity(int quantity)
    {
        if (quantity is < 1 or > MaxQuantity)
            return Result<Unit>.Failure($"Informe de 1 a {MaxQuantity} vagas por função.", 400);
        Quantity = quantity;
        return Result<Unit>.Success(Unit.Value);
    }
}
