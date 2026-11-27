using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Common.Text;
using GestaoColaboradores.Api.Domain.Events;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using GestaoColaboradores.Api.Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.EventRooms.Shared;

/// <summary>Validações e inclusão de salas, comuns ao cadastro do evento e à gestão de salas. Quem chama grava.</summary>
public sealed class EventRoomWriter(AppDbContext dbContext, ITenantContext tenantContext, TimeProvider clock)
{
    /// <summary>Máximo de salas por envio.</summary>
    public const int MaxPerRequest = 200;

    internal const string NotFound = "Sala não encontrada neste evento.";
    internal const string DuplicateNumber = "Já existe uma sala com este número no evento.";

    // Padrão de toda sala nova; as funções são localizadas pelo nome no catálogo da empresa.
    private static readonly string[] DefaultRoles = ["Chefe de sala", "Fiscal de sala"];

    /// <summary>Converte a entrada em dados de domínio, com as vagas padrão quando ausentes e conferindo as funções.</summary>
    public async Task<Result<IReadOnlyList<EventRoomData>>> ToDataAsync(IReadOnlyList<EventRoomInput> inputs, CancellationToken cancellationToken)
    {
        IReadOnlyList<RoomPositionData> defaults = [];
        if (inputs.Any(i => i.Positions is null))
        {
            var found = await FindDefaultPositionsAsync(cancellationToken);
            if (!found.IsSuccess)
                return Result<IReadOnlyList<EventRoomData>>.Failure(found.ErrorMessage!, found.ErrorStatusCode);
            defaults = found.Value;
        }

        var roleIds = inputs.SelectMany(i => i.Positions ?? []).Select(p => p.RoleId).Distinct().ToList();
        if (roleIds.Count > 0 && await dbContext.StaffRoles.CountAsync(r => roleIds.Contains(r.Id), cancellationToken) != roleIds.Count)
            return Result<IReadOnlyList<EventRoomData>>.Failure("Função não encontrada. Cadastre-a em Funções.", 400);

        return Result<IReadOnlyList<EventRoomData>>.Success(inputs.Select(i => new EventRoomData(
            i.Number, i.Participants, i.Block, i.Floor, i.ServiceType ?? RoomServiceType.Regular, i.Notes,
            i.Positions?.Select(p => new RoomPositionData(p.RoleId, p.Quantity)).ToList() ?? defaults)).ToList());
    }

    /// <summary>Prepara a inclusão das salas no evento; números repetidos no envio são recusados.</summary>
    public async Task<Result<IReadOnlyList<EventRoom>>> AddAsync(Guid eventId, IReadOnlyList<EventRoomInput> inputs, CancellationToken cancellationToken)
    {
        if (inputs.Count > MaxPerRequest)
            return Result<IReadOnlyList<EventRoom>>.Failure($"Cadastre no máximo {MaxPerRequest} salas por vez.", 400);
        var data = await ToDataAsync(inputs, cancellationToken);
        if (!data.IsSuccess)
            return Result<IReadOnlyList<EventRoom>>.Failure(data.ErrorMessage!, data.ErrorStatusCode);

        var now = clock.GetUtcNow();
        var rooms = new List<EventRoom>();
        foreach (var item in data.Value)
        {
            var created = EventRoom.Create(tenantContext.RequireTenantId(), eventId, item, now);
            if (!created.IsSuccess)
                return Result<IReadOnlyList<EventRoom>>.Failure(created.ErrorMessage!, created.ErrorStatusCode);
            if (rooms.Any(r => r.NormalizedNumber == created.Value.NormalizedNumber))
                return Result<IReadOnlyList<EventRoom>>.Failure($"A sala {created.Value.Number} está repetida.", 400);
            rooms.Add(created.Value);
        }

        dbContext.EventRooms.AddRange(rooms);
        return Result<IReadOnlyList<EventRoom>>.Success(rooms);
    }

    private async Task<Result<IReadOnlyList<RoomPositionData>>> FindDefaultPositionsAsync(CancellationToken cancellationToken)
    {
        var names = DefaultRoles.Select(SearchText.Normalize).ToList();
        var ids = await dbContext.StaffRoles.AsNoTracking().Where(r => names.Contains(r.NormalizedName)).Select(r => r.Id).ToListAsync(cancellationToken);
        return ids.Count == DefaultRoles.Length
            ? Result<IReadOnlyList<RoomPositionData>>.Success(ids.Select(id => new RoomPositionData(id, 1)).ToList())
            : Result<IReadOnlyList<RoomPositionData>>.Failure(
                $"As vagas padrão usam as funções {string.Join(" e ", DefaultRoles.Select(n => $"\"{n}\""))}. Cadastre-as em Funções ou defina as vagas da sala.", 400);
    }
}
