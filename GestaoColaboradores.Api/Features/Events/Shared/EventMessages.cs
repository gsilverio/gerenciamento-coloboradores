namespace GestaoColaboradores.Api.Features.Events.Shared;

/// <summary>Mensagens públicas reutilizadas pelos slices de eventos e colaboradores do evento.</summary>
internal static class EventMessages
{
    internal const string EventNotFound = "Evento não encontrado.";
    internal const string StaffMemberNotFound = "Colaborador não encontrado neste evento.";
    internal const string StaleVersion = "O registro foi alterado por outra pessoa. Recarregue os dados e revise a alteração.";
}
