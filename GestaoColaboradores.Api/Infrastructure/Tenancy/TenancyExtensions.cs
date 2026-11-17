using System.Security.Claims;
using GestaoColaboradores.Api.Domain.Tenants;
using GestaoColaboradores.Api.Infrastructure.Identity;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Serilog.Context;

namespace GestaoColaboradores.Api.Infrastructure.Tenancy;

/// <summary>Marca rotas que funcionam sem tenant ativo (sessão, troca de tenant, provisionamento, plataforma).</summary>
public sealed class AllowWithoutTenantAttribute : Attribute;

/// <summary>
/// Marca rotas públicas ("Trabalhe Conosco") cujo tenant vem do slug da rota (<c>{slug}</c>), não do token.
/// Slug inexistente ou de tenant inativo responde 404 antes do handler.
/// </summary>
public sealed class PublicTenantBySlugAttribute : Attribute
{
    /// <summary>Nome do parâmetro de rota com o slug.</summary>
    public const string RouteParameter = "slug";
}

/// <summary>Nomes das políticas de autorização por papel.</summary>
public static class TenancyPolicies
{
    /// <summary>Admin ou Owner do tenant ativo.</summary>
    public const string TenantAdmin = "TenantAdmin";

    /// <summary>Owner do tenant ativo.</summary>
    public const string TenantOwner = "TenantOwner";

    /// <summary>Administrador da plataforma.</summary>
    public const string PlatformAdmin = "PlatformAdmin";
}

/// <summary>Atalhos de metadados de tenancy para os endpoints.</summary>
public static class TenancyEndpointConventions
{
    /// <summary>Permite a rota sem tenant ativo.</summary>
    public static TBuilder AllowWithoutTenant<TBuilder>(this TBuilder builder) where TBuilder : IEndpointConventionBuilder =>
        builder.WithMetadata(new AllowWithoutTenantAttribute());

    /// <summary>Rota pública no tenant do slug da rota (ver <see cref="PublicTenantBySlugAttribute"/>); continua exigindo <c>AllowAnonymous</c> explícito.</summary>
    public static TBuilder UsePublicTenantBySlug<TBuilder>(this TBuilder builder) where TBuilder : IEndpointConventionBuilder =>
        builder.WithMetadata(new PublicTenantBySlugAttribute());
}

/// <summary>
/// Recusa rotas sem tenant resolvido, salvo as marcadas com <see cref="AllowWithoutTenantAttribute"/>: 403 orientando a
/// escolher uma empresa (<c>POST /auth/switch-tenant</c>) ou, nas rotas públicas por slug, 404 (slug inexistente ou inativo).
/// </summary>
internal sealed class TenantRequiredFilter(ITenantContext tenantContext) : IEndpointFilter
{
    internal const string Message = "Selecione uma empresa para continuar.";
    internal const string PublicTenantNotFound = "Página de cadastro não encontrada. Confira o link recebido.";

    public ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        if (tenantContext.TenantId is not null)
            return next(context);

        var metadata = context.HttpContext.GetEndpoint()?.Metadata;
        if (metadata?.GetMetadata<PublicTenantBySlugAttribute>() is not null)
            return ValueTask.FromResult<object?>(TypedResults.Problem(detail: PublicTenantNotFound, statusCode: StatusCodes.Status404NotFound));
        if (metadata?.GetMetadata<AllowWithoutTenantAttribute>() is null)
            return ValueTask.FromResult<object?>(TypedResults.Problem(detail: Message, statusCode: StatusCodes.Status403Forbidden));
        return next(context);
    }
}

/// <summary>Registro do contexto de tenant, da resolução por requisição e das políticas por papel.</summary>
internal static class TenancyExtensions
{
    internal static IServiceCollection AddTenancy(this IServiceCollection services)
    {
        services.AddScoped<TenantContext>();
        services.AddScoped<ITenantContext>(provider => provider.GetRequiredService<TenantContext>());
        services.AddScoped<TenantAccess>();
        services.AddScoped<TenantMemberProvisioning>();
        services.AddScoped<TenantOwnerGuard>();
        services.AddAuthorizationBuilder()
            .AddPolicy(TenancyPolicies.TenantAdmin, policy => policy.RequireAssertion(context =>
                Tenant(context)?.Role is TenantRole.Admin or TenantRole.Owner))
            .AddPolicy(TenancyPolicies.TenantOwner, policy => policy.RequireAssertion(context =>
                Tenant(context)?.Role is TenantRole.Owner))
            .AddPolicy(TenancyPolicies.PlatformAdmin, policy => policy.RequireAssertion(context =>
                Tenant(context)?.IsPlatformAdmin == true));
        return services;
    }

    /// <summary>
    /// Define o contexto de cada requisição depois da autenticação. Com usuário autenticado, lê a claim de tenant do token e
    /// **confere no banco** a cada requisição: usuário ativo, vínculo ativo e tenant ativo (papel e administrador da plataforma
    /// também vêm do banco). Vínculo removido perde acesso na requisição seguinte, sem esperar o token expirar.
    /// Rotas públicas marcadas com <see cref="PublicTenantBySlugAttribute"/> usam o tenant ativo do slug da rota, mesmo com token.
    /// O <c>TenantId</c> resolvido entra no contexto dos logs.
    /// </summary>
    internal static IApplicationBuilder UseTenantResolution(this IApplicationBuilder app) =>
        app.Use(async (context, next) =>
        {
            var tenantContext = context.RequestServices.GetRequiredService<TenantContext>();
            if (context.GetEndpoint()?.Metadata.GetMetadata<PublicTenantBySlugAttribute>() is not null)
                tenantContext.Set(await FindActiveTenantBySlugAsync(context), role: null);
            else if (ReadUserId(context.User) is { } userId)
                await ResolveAuthenticatedAsync(context, tenantContext, userId);
            else
                tenantContext.Set(null, null);

            using (LogContext.PushProperty("TenantId", tenantContext.TenantId))
                await next(context);
        });

    private static async Task ResolveAuthenticatedAsync(HttpContext context, TenantContext tenantContext, Guid userId)
    {
        var dbContext = context.RequestServices.GetRequiredService<AppDbContext>();
        var isPlatformAdmin = await dbContext.Users.AsNoTracking()
            .Where(user => user.Id == userId && user.IsActive)
            .Select(user => (bool?)user.IsPlatformAdmin)
            .SingleOrDefaultAsync(context.RequestAborted);
        if (isPlatformAdmin is null)
        {
            tenantContext.Set(null, null);
            return;
        }

        TenantRole? role = null;
        var requested = ReadTenantId(context.User);
        if (requested is { } tenantId)
            role = await context.RequestServices.GetRequiredService<TenantAccess>().FindRoleAsync(userId, tenantId, context.RequestAborted);
        tenantContext.Set(role is null ? null : requested, role, isPlatformAdmin.Value);
    }

    private static async Task<Guid?> FindActiveTenantBySlugAsync(HttpContext context)
    {
        if (context.GetRouteValue(PublicTenantBySlugAttribute.RouteParameter) is not string slug || slug.Length > Domain.Tenants.Tenant.SlugMaxLength)
            return null;
        var normalized = slug.Trim().ToLowerInvariant();
        return await context.RequestServices.GetRequiredService<AppDbContext>().Tenants.AsNoTracking()
            .Where(tenant => tenant.Slug == normalized && tenant.IsActive)
            .Select(tenant => (Guid?)tenant.Id)
            .SingleOrDefaultAsync(context.RequestAborted);
    }

    private static Guid? ReadUserId(ClaimsPrincipal user) =>
        user.Identity?.IsAuthenticated == true && Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    private static Guid? ReadTenantId(ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirstValue(AppClaimTypes.TenantId), out var id) && id != Guid.Empty ? id : null;

    private static ITenantContext? Tenant(AuthorizationHandlerContext context) =>
        (context.Resource as HttpContext)?.RequestServices.GetService<ITenantContext>();
}
