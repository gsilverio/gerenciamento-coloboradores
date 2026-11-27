using GestaoColaboradores.Api.Domain.Events;

namespace GestaoColaboradores.Api.Features.EventRegistration.Shared;

/// <summary>Link de inscrição do evento, para a coordenação.</summary>
/// <param name="Code">Código usado no link público; nulo se ainda não foi gerado.</param>
/// <param name="ExpiresAt">Fim da validade (UTC).</param>
/// <param name="IsExpired">O prazo do link terminou.</param>
/// <param name="IsEnabled">Inscrições liberadas pela coordenação.</param>
/// <param name="IsPast">A data do evento já passou (não aceita inscrições mesmo liberadas).</param>
/// <param name="Version">Versão do evento, enviada de volta na alteração.</param>
public sealed record EventRegistrationLinkResponse(string? Code, DateTimeOffset? ExpiresAt, bool IsExpired, bool IsEnabled, bool IsPast, Guid Version)
{
    internal static EventRegistrationLinkResponse From(Event entity, DateTimeOffset now) =>
        new(entity.RegistrationCode, entity.RegistrationExpiresAt, entity.RegistrationCode is not null && entity.IsRegistrationExpiredAt(now), entity.RegistrationsEnabled, entity.IsPastAt(now), entity.Version);
}
