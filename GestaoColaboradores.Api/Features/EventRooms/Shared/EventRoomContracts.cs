using System.Text.Json.Serialization;
using GestaoColaboradores.Api.Domain.Events;
using GestaoColaboradores.Api.Infrastructure.Http;

namespace GestaoColaboradores.Api.Features.EventRooms.Shared;

/// <summary>Dados de uma sala.</summary>
/// <param name="Number">Número real.</param>
/// <param name="Participants">Capacidade (opcional).</param>
/// <param name="Block">Bloco (opcional).</param>
/// <param name="Floor">Andar (opcional).</param>
/// <param name="ServiceType">Regular (padrão) ou Specialized.</param>
/// <param name="Notes">Observação (opcional).</param>
/// <param name="Positions">Vagas por função; ausente usa o padrão (1 Chefe de sala e 1 Fiscal de sala).</param>
public sealed record EventRoomInput(
    string? Number,
    int? Participants,
    string? Block,
    string? Floor,
    [property: JsonConverter(typeof(StrictStringEnumConverter<RoomServiceType>))] RoomServiceType? ServiceType,
    string? Notes,
    IReadOnlyList<RoomPositionInput>? Positions);

/// <summary>Vagas de uma função.</summary>
/// <param name="RoleId">Função do catálogo.</param>
/// <param name="Quantity">Quantidade.</param>
public sealed record RoomPositionInput(Guid RoleId, int Quantity);

/// <summary>Sala com vagas e pessoas.</summary>
/// <param name="Id">Identificador.</param>
/// <param name="Number">Número real.</param>
/// <param name="Participants">Capacidade.</param>
/// <param name="Block">Bloco.</param>
/// <param name="Floor">Andar.</param>
/// <param name="ServiceType">Regular ou Specialized.</param>
/// <param name="Notes">Observação.</param>
/// <param name="Version">Versão atual, enviada de volta em edições.</param>
/// <param name="Positions">Vagas por função.</param>
/// <param name="Staff">Pessoas do evento com este número de sala.</param>
public sealed record EventRoomResponse(
    Guid Id,
    string Number,
    int? Participants,
    string? Block,
    string? Floor,
    string ServiceType,
    string? Notes,
    Guid Version,
    IReadOnlyList<RoomPositionResponse> Positions,
    IReadOnlyList<RoomStaffResponse> Staff);

/// <summary>Vagas de uma função na sala.</summary>
/// <param name="RoleId">Função.</param>
/// <param name="RoleName">Nome da função.</param>
/// <param name="Quantity">Vagas.</param>
/// <param name="Filled">Pessoas da sala com essa função (pode passar das vagas).</param>
public sealed record RoomPositionResponse(Guid RoleId, string RoleName, int Quantity, int Filled);

/// <summary>Pessoa na sala.</summary>
/// <param name="Id">Alocação no evento.</param>
/// <param name="FullName">Nome.</param>
/// <param name="RoleId">Função.</param>
/// <param name="RoleName">Nome da função.</param>
public sealed record RoomStaffResponse(Guid Id, string FullName, Guid? RoleId, string? RoleName);
