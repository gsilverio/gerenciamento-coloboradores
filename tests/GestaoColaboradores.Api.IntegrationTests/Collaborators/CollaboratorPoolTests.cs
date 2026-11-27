using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace GestaoColaboradores.Api.IntegrationTests.Collaborators;

[Collection(ApiCollection.Name)]
public sealed class CollaboratorPoolTests(ApiFixture fixture)
{
    private static object SignUpBody(string cpf, string fullName = "Pessoa Cadastrada Fictícia", Guid? preferredRoleId = null,
        bool consentAccepted = true, string? website = null, string phone = "(96) 99123-4567", string state = "ap") => new
    {
        fullName,
        cpf,
        phone,
        preferredRoleId,
        postalCode = "68900-000",
        street = " Rua  Fictícia ",
        number = "100",
        complement = (string?)null,
        district = "Centro",
        city = "Macapá",
        state,
        notes = "Disponível aos fins de semana",
        consentAccepted,
        website,
    };

    private async Task<HttpResponseMessage> SignUpAsync(HttpClient client, object body) =>
        await client.PostAsJsonAsync(await fixture.SignUpPathAsync(), body);

    private static async Task<JsonElement> FindByCpfAsync(HttpClient client, string cpf, string extraQuery = "")
    {
        var page = await client.GetFromJsonAsync<JsonElement>($"/api/v1/collaborators?search={cpf}{extraQuery}");
        return page.GetProperty("items");
    }

    [Fact]
    public async Task Anonymous_sign_up_persists_normalized_data_and_appears_in_protected_list()
    {
        using var admin = fixture.CreateClient();
        var role = await TestData.CreateRoleAsync(admin, "Fiscal volante");
        using var anonymous = fixture.CreateAnonymousClient();
        var cpf = TestData.NewCpf();

        var response = await SignUpAsync(anonymous, SignUpBody(TestData.Masked(cpf), "  Pessoa   Cadastrada Fictícia ", role.Id()));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal("no-store", response.Headers.CacheControl?.ToString());
        var items = await FindByCpfAsync(admin, cpf);
        var collaborator = Assert.Single(items.EnumerateArray());
        Assert.Equal("Pessoa Cadastrada Fictícia", collaborator.GetProperty("fullName").GetString());
        Assert.Equal(cpf, collaborator.GetProperty("cpf").GetString());
        Assert.Equal("96991234567", collaborator.GetProperty("phone").GetString());
        Assert.Equal(role.Id(), collaborator.Id("preferredRoleId"));
        Assert.Equal(role.GetProperty("name").GetString(), collaborator.GetProperty("preferredRoleName").GetString());
        Assert.Equal("68900000", collaborator.GetProperty("postalCode").GetString());
        Assert.Equal("Rua Fictícia", collaborator.GetProperty("street").GetString());
        Assert.Equal("AP", collaborator.GetProperty("state").GetString());
        Assert.Equal(0, collaborator.GetProperty("eventCount").GetInt32());

        var byCity = await admin.GetFromJsonAsync<JsonElement>($"/api/v1/collaborators?city=MACAPA&state=AP&preferredRoleId={role.Id()}");
        Assert.Contains(byCity.GetProperty("items").EnumerateArray(), c => c.GetProperty("cpf").GetString() == cpf);
    }

    [Fact]
    public async Task Protected_list_requires_authentication()
    {
        using var anonymous = fixture.CreateAnonymousClient();

        var response = await anonymous.GetAsync("/api/v1/collaborators");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Public_roles_list_is_anonymous_and_exposes_only_id_and_name()
    {
        using var admin = fixture.CreateClient();
        var role = await TestData.CreateRoleAsync(admin, "Ledor público");
        using var anonymous = fixture.CreateAnonymousClient();
        var code = await TestData.SignUpCodeAsync(admin);

        var page = await anonymous.GetFromJsonAsync<JsonElement>($"/api/v1/sign-up-links/{code}/roles?pageSize=100");

        Assert.True(page.GetProperty("totalCount").GetInt32() > 0);
        var first = page.GetProperty("items")[0];
        Assert.Equal(["id", "name"], first.EnumerateObject().Select(p => p.Name).ToArray());
        var total = page.GetProperty("totalCount").GetInt32();
        var all = new List<JsonElement>(page.GetProperty("items").EnumerateArray());
        for (var p = 2; all.Count < total; p++)
            all.AddRange((await anonymous.GetFromJsonAsync<JsonElement>($"/api/v1/sign-up-links/{code}/roles?pageSize=100&page={p}")).GetProperty("items").EnumerateArray());
        Assert.Contains(all, r => r.Id() == role.Id());
    }

    [Fact]
    public async Task Duplicate_cpf_is_rejected_without_overwriting_existing_data()
    {
        using var anonymous = fixture.CreateAnonymousClient();
        using var admin = fixture.CreateClient();
        var cpf = TestData.NewCpf();
        (await SignUpAsync(anonymous, SignUpBody(cpf, "Pessoa Original"))).EnsureSuccessStatusCode();

        var duplicate = await SignUpAsync(anonymous, SignUpBody(TestData.Masked(cpf), "Pessoa Impostora"));

        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        var collaborator = Assert.Single((await FindByCpfAsync(admin, cpf)).EnumerateArray());
        Assert.Equal("Pessoa Original", collaborator.GetProperty("fullName").GetString());
    }

    [Theory]
    [InlineData("phone", "123", "Telefone inválido. Informe DDD e número (ex.: (96) 99999-9999).")]
    [InlineData("state", "XX", "UF inválida.")]
    [InlineData("consent", "false", "É preciso concordar com o uso dos dados para concluir o cadastro.")]
    public async Task Invalid_sign_up_returns_400_and_is_not_saved(string field, string value, string message)
    {
        using var anonymous = fixture.CreateAnonymousClient();
        using var admin = fixture.CreateClient();
        var cpf = TestData.NewCpf();
        var body = field switch
        {
            "phone" => SignUpBody(cpf, phone: value),
            "state" => SignUpBody(cpf, state: value),
            _ => SignUpBody(cpf, consentAccepted: false),
        };

        var response = await SignUpAsync(anonymous, body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(message, (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("detail").GetString());
        Assert.Empty((await FindByCpfAsync(admin, cpf)).EnumerateArray());
    }

    [Fact]
    public async Task Honeypot_filled_returns_success_but_discards_submission()
    {
        using var anonymous = fixture.CreateAnonymousClient();
        using var admin = fixture.CreateClient();
        var cpf = TestData.NewCpf();

        var response = await SignUpAsync(anonymous, SignUpBody(cpf, website: "https://spam.example"));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty((await FindByCpfAsync(admin, cpf)).EnumerateArray());
    }

    [Fact]
    public async Task Link_to_event_copies_data_keeps_reference_and_skips_who_is_already_there()
    {
        using var anonymous = fixture.CreateAnonymousClient();
        using var admin = fixture.CreateClient();
        var preferred = await TestData.CreateRoleAsync(admin, "Chefe de sala");
        var eventId = (await TestData.CreateEventAsync(admin)).Id();
        var newCpf = TestData.NewCpf();
        var existingCpf = TestData.NewCpf();
        (await SignUpAsync(anonymous, SignUpBody(newCpf, "Pessoa Nova Base", preferred.Id()))).EnsureSuccessStatusCode();
        (await SignUpAsync(anonymous, SignUpBody(existingCpf, "Pessoa Já Alocada"))).EnsureSuccessStatusCode();
        (await TestData.AddStaffAsync(admin, eventId, new { fullName = "Pessoa Já Alocada", cpf = existingCpf })).EnsureSuccessStatusCode();
        var newId = (await FindByCpfAsync(admin, newCpf))[0].Id();
        var existingId = (await FindByCpfAsync(admin, existingCpf))[0].Id();

        Assert.Empty((await FindByCpfAsync(admin, existingCpf, $"&notInEventId={eventId}")).EnumerateArray());
        Assert.Single((await FindByCpfAsync(admin, newCpf, $"&notInEventId={eventId}")).EnumerateArray());

        var response = await admin.PostAsJsonAsync($"/api/v1/events/{eventId}/staff/from-collaborators",
            new { collaboratorIds = new[] { newId, existingId }, roleId = (Guid?)null });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, result.GetProperty("added").GetInt32());
        Assert.Equal(1, result.GetProperty("skipped").GetInt32());

        var staff = await admin.GetFromJsonAsync<JsonElement>($"/api/v1/events/{eventId}/staff?search={newCpf}");
        var member = Assert.Single(staff.GetProperty("items").EnumerateArray());
        Assert.Equal("Pessoa Nova Base", member.GetProperty("fullName").GetString());
        Assert.Equal(preferred.Id(), member.Id("roleId"));
        Assert.Equal(newId, member.Id("collaboratorId"));
        Assert.Equal("Pending", member.GetProperty("attendance").GetString());
        Assert.Equal(1, (await FindByCpfAsync(admin, newCpf))[0].GetProperty("eventCount").GetInt32());
    }

    [Fact]
    public async Task Link_with_explicit_role_overrides_preference_and_unknown_collaborator_returns_404()
    {
        using var anonymous = fixture.CreateAnonymousClient();
        using var admin = fixture.CreateClient();
        var role = await TestData.CreateRoleAsync(admin, "Fiscal de banheiro");
        var eventId = (await TestData.CreateEventAsync(admin)).Id();
        var cpf = TestData.NewCpf();
        (await SignUpAsync(anonymous, SignUpBody(cpf))).EnsureSuccessStatusCode();
        var id = (await FindByCpfAsync(admin, cpf))[0].Id();

        var unknown = await admin.PostAsJsonAsync($"/api/v1/events/{eventId}/staff/from-collaborators",
            new { collaboratorIds = new[] { id, Guid.CreateVersion7() }, roleId = role.Id() });
        var linked = await admin.PostAsJsonAsync($"/api/v1/events/{eventId}/staff/from-collaborators",
            new { collaboratorIds = new[] { id }, roleId = role.Id() });

        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        Assert.Equal(HttpStatusCode.OK, linked.StatusCode);
        var staff = await admin.GetFromJsonAsync<JsonElement>($"/api/v1/events/{eventId}/staff?search={cpf}");
        Assert.Equal(role.Id(), Assert.Single(staff.GetProperty("items").EnumerateArray()).Id("roleId"));
    }

    [Fact]
    public async Task Deleting_preferred_role_clears_preference_without_removing_collaborator()
    {
        using var anonymous = fixture.CreateAnonymousClient();
        using var admin = fixture.CreateClient();
        var role = await TestData.CreateRoleAsync(admin, "Função temporária");
        var cpf = TestData.NewCpf();
        (await SignUpAsync(anonymous, SignUpBody(cpf, preferredRoleId: role.Id()))).EnsureSuccessStatusCode();

        var deleted = await admin.DeleteAsync($"/api/v1/roles/{role.Id()}");

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        var collaborator = Assert.Single((await FindByCpfAsync(admin, cpf)).EnumerateArray());
        Assert.Equal(JsonValueKind.Null, collaborator.GetProperty("preferredRoleId").ValueKind);
    }
}
