namespace GestaoColaboradores.Api.Domain.Events;

/// <summary>Presença do colaborador no dia do evento.</summary>
public enum AttendanceStatus
{
    /// <summary>Ainda não registrada.</summary>
    Pending,

    /// <summary>Compareceu.</summary>
    Present,

    /// <summary>Não compareceu.</summary>
    Absent,
}
