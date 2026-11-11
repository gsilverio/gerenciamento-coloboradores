using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace GestaoColaboradores.Api.Infrastructure.Identity;

/// <summary>
/// Registro do ASP.NET Core Identity com bearer token nativo: usuários sem papéis, lockout, política de senha,
/// chaves do Data Protection persistidas e fallback policy que exige autenticação em toda rota.
/// </summary>
internal static class IdentityExtensions
{
    internal static IServiceCollection AddAppIdentity(this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddOptions<AuthTokenOptions>()
            .Bind(configuration.GetSection("Authentication"))
            .Validate(o => o.AccessTokenLifetime > TimeSpan.Zero && o.AccessTokenLifetime <= TimeSpan.FromHours(1),
                "Authentication:AccessTokenLifetime deve ficar entre 0 e 1 hora.")
            .Validate(o => o.RefreshTokenLifetime > o.AccessTokenLifetime && o.RefreshTokenLifetime <= TimeSpan.FromDays(30),
                "Authentication:RefreshTokenLifetime deve ser maior que o access token e no máximo 30 dias.")
            .Validate(o => !string.IsNullOrWhiteSpace(o.KeysPath), "Configure Authentication:KeysPath.")
            .ValidateOnStart();

        services.AddOptions<ProvisioningOptions>()
            .Bind(configuration.GetSection("Provisioning"))
            .Validate(o => string.IsNullOrEmpty(o.Key) || o.Key.Length >= ProvisioningOptions.MinimumKeyLength,
                $"Provisioning:Key deve ter pelo menos {ProvisioningOptions.MinimumKeyLength} caracteres (ou ficar vazia para desligar o provisionamento).")
            .ValidateOnStart();

        // Lido direto da configuração: o diretório é necessário durante o registro do Data Protection.
        var keysPath = configuration["Authentication:KeysPath"] is { Length: > 0 } configured ? configured : new AuthTokenOptions().KeysPath;
        services.AddDataProtection()
            .SetApplicationName("GestaoColaboradores")
            .PersistKeysToFileSystem(new DirectoryInfo(Path.GetFullPath(Path.Combine(environment.ContentRootPath, keysPath))));

        services.AddAuthentication(IdentityConstants.BearerScheme).AddBearerToken(IdentityConstants.BearerScheme);
        services.AddOptions<BearerTokenOptions>(IdentityConstants.BearerScheme)
            .Configure<IOptions<AuthTokenOptions>>((bearer, tokens) =>
            {
                bearer.BearerTokenExpiration = tokens.Value.AccessTokenLifetime;
                bearer.RefreshTokenExpiration = tokens.Value.RefreshTokenLifetime;
            });

        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder(IdentityConstants.BearerScheme).RequireAuthenticatedUser().Build());

        services.AddIdentityCore<AppUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = PasswordPolicy.MinimumLength;
                options.Password.RequiredUniqueChars = PasswordPolicy.RequiredUniqueChars;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddEntityFrameworkStores<AppDbContext>()
            .AddSignInManager()
            .AddClaimsPrincipalFactory<AppUserClaimsPrincipalFactory>()
            .AddErrorDescriber<PtBrIdentityErrorDescriber>()
            .AddPasswordValidator<CommonPasswordValidator>();

        services.AddScoped<AuthTokenService>();
        return services;
    }
}
