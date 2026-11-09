using FluentValidation;

namespace GestaoColaboradores.Api.Infrastructure.DependencyInjection;

/// <summary>Registro dos handlers e validadores dos slices (scoped, injetados diretamente nos endpoints).</summary>
internal static class ApplicationExtensions
{
    internal static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddValidatorsFromAssemblyContaining<Program>(ServiceLifetime.Scoped, includeInternalTypes: true);
        // Registrar handlers aqui, ex.: services.AddScoped<CreateEmployeeCommandHandler>();
        return services;
    }
}
