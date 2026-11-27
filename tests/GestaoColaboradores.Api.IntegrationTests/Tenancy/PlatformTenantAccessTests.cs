using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using GestaoColaboradores.Api.Domain.Events;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GestaoColaboradores.Api.IntegrationTests.Tenancy;

/// <summary>
/// Administrador da plataforma nas telas das empresas (decisão de 26/11/2026): entra em qualquer empresa ativa pela troca de
/// empresa, como responsável, sem precisar de vínculo; empresa inativa continua fechada.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class PlatformTenantAccessTests(ApiFixture fixture)
{
    [Fact]
    public async Task Platform_admin_lists_every_active_tenant_and_works_in_one_without_membership()
    {
        var tenantId = await fixture.CreateTenantAsync();
        var evt = Event.Create(tenantId, "Evento da coordenação", new DateOnly(2026, 12, 5), null, DateTimeOffset.UtcNow).Value;
        await fixture.InTenantAsync(tenantId, async dbContext =>
        {
            dbContext.Events.Add(evt);
            await dbContext.SaveChangesAsync();
        });
        using var platform = fixture.CreatePlatformAdminClient();

        var me = await platform.GetFromJsonAsync<JsonElement>("/api/v1/auth/me");
        var switched = await platform.PostAsJsonAsync("/api/v1/auth/switch-tenant", new { tenantId });
        var body = await switched.Content.ReadFromJsonAsync<JsonElement>();
        using var inTenant = fixture.CreateAnonymousClient();
        inTenant.DefaultRequestHeaders.Authorization = new("Bearer", body.GetProperty("accessToken").GetString());
        var events = await inTenant.GetFromJsonAsync<JsonElement>("/api/v1/events?pageSize=100");
        var members = await inTenant.GetFromJsonAsync<JsonElement>("/api/v1/tenant/members?pageSize=100");
        var created = await inTenant.PostAsJsonAsync("/api/v1/roles", new { name = "Função criada pela plataforma", description = (string?)null });

        var listed = me.GetProperty("tenants").EnumerateArray().Single(t => t.Id() == tenantId);
        Assert.Equal("Owner", listed.GetProperty("role").GetString());
        Assert.Equal(HttpStatusCode.OK, switched.StatusCode);
        Assert.Equal("Owner", body.GetProperty("tenantRole").GetString());
        Assert.Equal(evt.Id, Assert.Single(events.GetProperty("items").EnumerateArray()).Id());
        // O acesso não cria vínculo: a plataforma não aparece entre os usuários da empresa.
        Assert.Empty(members.GetProperty("items").EnumerateArray());
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        await fixture.InTenantAsync(tenantId, async dbContext =>
            Assert.True(await dbContext.StaffRoles.AnyAsync(r => r.Name == "Função criada pela plataforma")));
    }

    [Fact]
    public async Task Inactive_tenant_stays_closed_to_the_platform_admin()
    {
        var tenantId = await fixture.CreateTenantAsync();
        await using (var scope = fixture.Api.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<AppDbContext>().Tenants
                .Where(t => t.Id == tenantId)
                .ExecuteUpdateAsync(set => set.SetProperty(t => t.IsActive, false));
        }
        using var platform = fixture.CreatePlatformAdminClient();

        var me = await platform.GetFromJsonAsync<JsonElement>("/api/v1/auth/me");
        var switched = await platform.PostAsJsonAsync("/api/v1/auth/switch-tenant", new { tenantId });

        Assert.DoesNotContain(me.GetProperty("tenants").EnumerateArray(), t => t.Id() == tenantId);
        Assert.Equal(HttpStatusCode.Forbidden, switched.StatusCode);
    }
}
