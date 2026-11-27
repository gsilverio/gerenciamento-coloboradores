using GestaoColaboradores.Api.Common.Pagination;
using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Domain.Events;
using GestaoColaboradores.Api.Features.Events.Shared;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.EventRooms.ListEventRoomHistory;

/// <summary>Registro do histórico da sala.</summary>
/// <param name="Id">Identificador.</param>
/// <param name="OccurredAt">Instante.</param>
/// <param name="ActorName">Quem fez (usuário, "Link de inscrição" ou "Sistema").</param>
/// <param name="Action">RoomChanged, PositionAdded, PositionChanged, PositionRemoved, RoomDeleted, StaffEntered, StaffLeft ou StaffChanged.</param>
/// <param name="RoomNumber">Número da sala no momento.</param>
/// <param name="Field">Campo alterado (ex.: Participants, Attendance) ou, nas vagas, o nome da função.</param>
/// <param name="OldValue">Valor anterior.</param>
/// <param name="NewValue">Valor novo.</param>
/// <param name="StaffName">Pessoa envolvida.</param>
/// <param name="StaffCpf">CPF da pessoa (11 dígitos).</param>
public sealed record RoomHistoryEntryResponse(
    Guid Id, DateTimeOffset OccurredAt, string ActorName, string Action, string RoomNumber, string? Field, string? OldValue, string? NewValue,
    string? StaffName, string? StaffCpf)
{
    internal static string ActionName(RoomHistoryAction action) => action.ToString();
}

/// <summary>Lista o histórico de uma sala do evento, do mais recente ao mais antigo (inclusive de sala já excluída).</summary>
public sealed class ListEventRoomHistoryQueryHandler(AppDbContext dbContext)
{
    /// <summary>Retorna a página ou 404 se o evento não existir.</summary>
    public async Task<Result<Page<RoomHistoryEntryResponse>>> HandleAsync(Guid eventId, Guid roomId, PaginationRequest pagination, CancellationToken cancellationToken)
    {
        if (!await dbContext.Events.AnyAsync(e => e.Id == eventId, cancellationToken))
            return Result<Page<RoomHistoryEntryResponse>>.Failure(EventMessages.EventNotFound, 404);

        var page = await dbContext.EventRoomHistory.AsNoTracking()
            .Where(h => h.EventId == eventId && h.RoomId == roomId)
            .OrderByDescending(h => h.OccurredAt).ThenByDescending(h => h.Id)
            .Select(h => new RoomHistoryEntryResponse(h.Id, h.OccurredAt, h.ActorName, RoomHistoryEntryResponse.ActionName(h.Action), h.RoomNumber,
                h.Field, h.OldValue, h.NewValue, h.StaffName, h.StaffCpf == null ? null : h.StaffCpf.Value))
            .ToPageAsync(pagination, cancellationToken);
        return Result<Page<RoomHistoryEntryResponse>>.Success(page);
    }
}
