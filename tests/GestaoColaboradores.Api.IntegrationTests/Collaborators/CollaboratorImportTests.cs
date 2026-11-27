using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using ClosedXML.Excel;
using GestaoColaboradores.Api.Domain.Collaborators;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.IntegrationTests.Collaborators;

/// <summary>Importação de planilha para a base: cadastros pendentes até a pessoa se cadastrar.</summary>
[Collection(ApiCollection.Name)]
public sealed class CollaboratorImportTests(ApiFixture fixture)
{
    [Fact]
    public async Task Xlsx_import_creates_pending_people_and_reports_invalid_and_duplicates()
    {
        using var client = fixture.CreateClient();
        var existing = TestData.NewCpf();
        await SignUpAsync(existing);
        var masked = TestData.NewCpf();
        var numeric = LeadingZeroCpf();
        var repeated = TestData.NewCpf();

        var file = Xlsx(sheet =>
        {
            sheet.Cell(1, 1).Value = "NOME COMPLETO";
            sheet.Cell(1, 2).Value = "CPF";
            sheet.Cell(2, 1).Value = "  Pessoa   Mascarada ";
            sheet.Cell(2, 2).Value = TestData.Masked(masked);
            sheet.Cell(3, 1).Value = "Pessoa Numérica";
            sheet.Cell(3, 2).Value = long.Parse(numeric); // célula numérica: perde o zero à esquerda
            sheet.Cell(4, 1).Value = "Pessoa Repetida";
            sheet.Cell(4, 2).Value = repeated;
            sheet.Cell(5, 1).Value = "Pessoa Repetida de Novo";
            sheet.Cell(5, 2).Value = repeated;
            sheet.Cell(6, 1).Value = "Já Cadastrada";
            sheet.Cell(6, 2).Value = existing;
            sheet.Cell(7, 1).Value = "CPF Errado";
            sheet.Cell(7, 2).Value = "123.456.789-00";
            sheet.Cell(8, 1).Value = "";
            sheet.Cell(8, 2).Value = TestData.NewCpf();
        });

        var response = await Upload(client, file, "planilha.xlsx");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(3, result.GetProperty("imported").GetInt32());
        Assert.Equal(2, result.GetProperty("skipped").GetInt32());
        Assert.Equal(2, result.GetProperty("invalid").GetInt32());
        var issueRows = result.GetProperty("issues").EnumerateArray().Select(i => i.GetProperty("row").GetInt32()).Order().ToArray();
        Assert.Equal([5, 6, 7, 8], issueRows);

        var people = await BaseAsync(client, "pending=true&pageSize=100");
        Assert.Contains(people, p => p.GetProperty("fullName").GetString() == "Pessoa Mascarada" && p.GetProperty("cpf").GetString() == masked);
        var numericPerson = Assert.Single(people, p => p.GetProperty("cpf").GetString() == numeric);
        Assert.True(numericPerson.GetProperty("isPending").GetBoolean());
        Assert.Equal(JsonValueKind.Null, numericPerson.GetProperty("phone").ValueKind);
        Assert.DoesNotContain(people, p => p.GetProperty("cpf").GetString() == existing);
    }

    [Fact]
    public async Task Csv_import_with_semicolon_and_latin1_is_accepted()
    {
        using var client = fixture.CreateClient();
        var cpf = TestData.NewCpf();
        var csv = $"Nome;CPF\r\n\"Conceição, da Silva\";{TestData.Masked(cpf)}\r\n";

        var response = await Upload(client, Encoding.Latin1.GetBytes(csv), "lista.csv");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(1, (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("imported").GetInt32());
        Assert.Equal("Conceição, da Silva", Assert.Single(await BaseAsync(client, $"search={cpf}")).GetProperty("fullName").GetString());
    }

    [Theory]
    [InlineData("lista.txt", "Formato não suportado. Envie um arquivo .xlsx ou .csv.")]
    [InlineData("quebrado.xlsx", "Não foi possível ler o arquivo. Verifique se é uma planilha .xlsx ou um .csv válido.")]
    public async Task Unsupported_or_corrupted_file_returns_400(string fileName, string message)
    {
        using var client = fixture.CreateClient();

        var response = await Upload(client, Encoding.UTF8.GetBytes("não é uma planilha"), fileName);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(message, (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("detail").GetString());
    }

    [Fact]
    public async Task Pending_person_is_completed_by_the_sign_up_and_the_event_allocation_follows()
    {
        using var client = fixture.CreateClient();
        var cpf = TestData.NewCpf();
        (await ImportAsync(client, "Nome da Planilha", cpf)).EnsureSuccessStatusCode();
        var pending = Assert.Single(await BaseAsync(client, $"search={cpf}"));
        var eventId = (await TestData.CreateEventAsync(client)).Id();

        // Pendente pode ser vinculado ao evento; favorito exige cadastro concluído.
        var linked = await client.PostAsJsonAsync($"/api/v1/events/{eventId}/staff/from-collaborators", new { collaboratorIds = new[] { pending.Id() }, roleId = (Guid?)null });
        var notInEvent = await BaseAsync(client, $"search={cpf}&notInEventId={eventId}");
        var favorite = await client.PutAsJsonAsync($"/api/v1/collaborators/{pending.Id()}/favorite", new { isFavorite = true });
        await SignUpAsync(cpf);
        var completed = Assert.Single(await BaseAsync(client, $"search={cpf}"));
        var staff = await client.GetFromJsonAsync<JsonElement>($"/api/v1/events/{eventId}/staff");
        var again = await ImportAsync(client, "Nome da Planilha", cpf);

        Assert.Equal(HttpStatusCode.OK, linked.StatusCode);
        Assert.Empty(notInEvent);
        Assert.Equal(HttpStatusCode.NotFound, favorite.StatusCode);
        Assert.False(completed.GetProperty("isPending").GetBoolean());
        Assert.Equal("Pessoa Cadastrada Fictícia", completed.GetProperty("fullName").GetString());
        var member = Assert.Single(staff.GetProperty("items").EnumerateArray());
        // Evento ainda por vir: a alocação passa a usar o nome do cadastro concluído.
        Assert.Equal("Pessoa Cadastrada Fictícia", member.GetProperty("fullName").GetString());
        Assert.Equal(completed.Id(), member.Id("collaboratorId"));
        Assert.Equal(1, (await again.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("skipped").GetInt32());
    }

    [Fact]
    public async Task Pending_and_completed_share_one_alphabetical_paging_and_the_filters()
    {
        using var client = fixture.CreateClient();
        var marker = TestData.Unique("Ordem");
        (await ImportAsync(client, $"{marker} B", TestData.NewCpf())).EnsureSuccessStatusCode();
        (await ImportAsync(client, $"{marker} D", TestData.NewCpf())).EnsureSuccessStatusCode();
        await SignUpAsync(TestData.NewCpf(), $"{marker} A");
        await SignUpAsync(TestData.NewCpf(), $"{marker} C");
        var search = $"search={Uri.EscapeDataString(marker)}";
        async Task<string> LettersAsync(string query) =>
            string.Concat((await BaseAsync(client, $"{search}&{query}")).Select(p => p.GetProperty("fullName").GetString()![^1]));

        Assert.Equal("ABC", await LettersAsync("pageSize=3"));
        Assert.Equal("D", await LettersAsync("pageSize=3&page=2"));
        Assert.Equal("BD", await LettersAsync("pending=true"));
        Assert.Equal("AC", await LettersAsync("pending=false"));
        Assert.Equal("AC", await LettersAsync("state=AP"));
        Assert.Equal("AC", await LettersAsync("favorite=false"));
    }

    [Fact]
    public async Task Pending_person_can_be_removed_and_is_isolated_between_tenants()
    {
        using var client = fixture.CreateClient();
        var cpf = TestData.NewCpf();
        (await ImportAsync(client, "Pessoa Importada", cpf)).EnsureSuccessStatusCode();
        var pending = Assert.Single(await BaseAsync(client, $"search={cpf}"));
        var otherTenant = await fixture.CreateTenantAsync();
        var foreign = PendingCollaborator.Create(otherTenant, "Pessoa de Outra Empresa", cpf, DateTimeOffset.UtcNow).Value;
        await fixture.InTenantAsync(otherTenant, async dbContext =>
        {
            dbContext.PendingCollaborators.Add(foreign);
            await dbContext.SaveChangesAsync();
        });
        var eventId = (await TestData.CreateEventAsync(client)).Id();

        var foreignDelete = await client.DeleteAsync($"/api/v1/collaborators/pending/{foreign.Id}");
        var foreignLink = await client.PostAsJsonAsync($"/api/v1/events/{eventId}/staff/from-collaborators", new { collaboratorIds = new[] { foreign.Id }, roleId = (Guid?)null });
        var removed = await client.DeleteAsync($"/api/v1/collaborators/pending/{pending.Id()}");
        var again = await client.DeleteAsync($"/api/v1/collaborators/pending/{pending.Id()}");

        Assert.Equal(HttpStatusCode.NotFound, foreignDelete.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, foreignLink.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, again.StatusCode);
        Assert.Empty(await BaseAsync(client, $"search={cpf}"));
        await fixture.InTenantAsync(otherTenant, async dbContext =>
            Assert.True(await dbContext.PendingCollaborators.AnyAsync(p => p.Id == foreign.Id)));
    }

    [Fact]
    public async Task Adding_to_an_event_by_cpf_uses_the_base_or_creates_a_pending_person()
    {
        using var client = fixture.CreateClient();
        var eventId = (await TestData.CreateEventAsync(client)).Id();
        var registered = TestData.NewCpf();
        var imported = TestData.NewCpf();
        var unknown = TestData.NewCpf();
        var elsewhere = TestData.NewCpf();
        await SignUpAsync(registered, "Nome do Cadastro");
        (await ImportAsync(client, "Nome da Planilha", imported)).EnsureSuccessStatusCode();
        var otherTenant = await fixture.CreateTenantAsync();
        var foreign = Collaborator.SignUp(otherTenant, new CollaboratorData("Nome em Outra Empresa", elsewhere, "(96) 99123-4567", null,
            "68900-000", "Rua Original", "1", null, "Centro", "Macapá", "AP", null), consentAccepted: true, DateTimeOffset.UtcNow).Value;
        await fixture.InTenantAsync(otherTenant, async dbContext =>
        {
            dbContext.AddRange(foreign, TenantCollaborator.SignUp(otherTenant, foreign.Id, null, true, DateTimeOffset.UtcNow).Value);
            await dbContext.SaveChangesAsync();
        });

        var fromBase = await AddAsync(client, eventId, registered, "Nome Digitado");
        var fromPending = await AddAsync(client, eventId, imported, null);
        var withoutName = await TestData.AddStaffAsync(client, eventId, new { cpf = unknown });
        var brandNew = await AddAsync(client, eventId, unknown, "Pessoa Nova");
        var fromElsewhere = await AddAsync(client, eventId, elsewhere, "Digitado Aqui");
        var repeated = await TestData.AddStaffAsync(client, eventId, new { fullName = "Outra", cpf = unknown });

        Assert.Equal("Nome do Cadastro", fromBase.GetProperty("fullName").GetString());
        Assert.NotEqual(JsonValueKind.Null, fromBase.GetProperty("collaboratorId").ValueKind);
        Assert.Equal("Nome da Planilha", fromPending.GetProperty("fullName").GetString());
        Assert.Equal(HttpStatusCode.BadRequest, withoutName.StatusCode);
        Assert.Equal("Pessoa Nova", brandNew.GetProperty("fullName").GetString());
        // Cadastro de outra empresa é reutilizado: nome do cadastro, sem duplicar e sem mostrar o contato até a pessoa aceitar.
        Assert.Equal("Nome em Outra Empresa", fromElsewhere.GetProperty("fullName").GetString());
        Assert.Equal(foreign.Id, fromElsewhere.Id("collaboratorId"));
        Assert.Equal(HttpStatusCode.Conflict, repeated.StatusCode);
        foreach (var cpf in new[] { imported, unknown })
            Assert.True(Assert.Single(await BaseAsync(client, $"search={cpf}")).GetProperty("isPending").GetBoolean());
        var linked = Assert.Single(await BaseAsync(client, $"search={elsewhere}"));
        Assert.True(linked.GetProperty("awaitingConsent").GetBoolean());
        Assert.Equal(JsonValueKind.Null, linked.GetProperty("phone").ValueKind);
        Assert.Equal(JsonValueKind.Null, linked.GetProperty("street").ValueKind);
        await fixture.InTenantAsync(otherTenant, async dbContext =>
            Assert.Equal("Rua Original", (await dbContext.Collaborators.AsNoTracking().SingleAsync(c => c.Id == foreign.Id)).Street));
        Assert.False(Assert.Single(await BaseAsync(client, $"search={registered}")).GetProperty("isPending").GetBoolean());
    }

    [Fact]
    public async Task Lookup_reveals_only_the_name_and_consent_on_the_link_shows_the_contact()
    {
        using var client = fixture.CreateClient();
        using var anonymous = fixture.CreateAnonymousClient();
        var cpf = TestData.NewCpf();
        var otherTenant = await fixture.CreateTenantAsync();
        var foreign = Collaborator.SignUp(otherTenant, new CollaboratorData("Nome em Outra Empresa", cpf, "(96) 99123-4567", null,
            "68900-000", "Rua Original", "1", null, "Centro", "Macapá", "AP", null), consentAccepted: true, DateTimeOffset.UtcNow).Value;
        await fixture.InTenantAsync(otherTenant, async dbContext =>
        {
            dbContext.AddRange(foreign, TenantCollaborator.SignUp(otherTenant, foreign.Id, null, true, DateTimeOffset.UtcNow).Value);
            await dbContext.SaveChangesAsync();
        });
        var eventId = (await TestData.CreateEventAsync(client)).Id();

        var lookup = await client.GetFromJsonAsync<JsonElement>($"/api/v1/collaborators/lookup?cpf={cpf}");
        var unknown = await client.GetFromJsonAsync<JsonElement>($"/api/v1/collaborators/lookup?cpf={TestData.NewCpf()}");
        var invalid = await client.GetAsync("/api/v1/collaborators/lookup?cpf=123");
        await AddAsync(client, eventId, cpf, null);
        var afterAdd = await client.GetFromJsonAsync<JsonElement>($"/api/v1/collaborators/lookup?cpf={cpf}");
        var registration = await client.GetFromJsonAsync<JsonElement>($"/api/v1/events/{eventId}/registration");
        var link = await (await client.PostAsJsonAsync($"/api/v1/events/{eventId}/registration/link",
            new { keepCode = false, expectedVersion = registration.Id("version") })).Content.ReadFromJsonAsync<JsonElement>();
        var accepted = await anonymous.PostAsJsonAsync($"/api/v1/event-links/{link.GetProperty("code").GetString()}/registrations",
            new { cpf, consentAccepted = true, website = "" });
        var person = Assert.Single(await BaseAsync(client, $"search={cpf}"));

        Assert.Equal(["status", "fullName", "isFavorite", "preferredRoles"], lookup.EnumerateObject().Select(p => p.Name));
        Assert.Equal("Registered", lookup.GetProperty("status").GetString());
        Assert.Equal("Nome em Outra Empresa", lookup.GetProperty("fullName").GetString());
        Assert.Equal("NotFound", unknown.GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Equal("InBase", afterAdd.GetProperty("status").GetString());
        Assert.Equal("""{"status":"AlreadyRegistered"}""", await accepted.Content.ReadAsStringAsync());
        Assert.False(person.GetProperty("awaitingConsent").GetBoolean());
        Assert.Equal("Rua Original", person.GetProperty("street").GetString());
    }

    private static async Task<JsonElement> AddAsync(HttpClient client, Guid eventId, string cpf, string? fullName)
    {
        var response = await TestData.AddStaffAsync(client, eventId, new { fullName, cpf });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private async Task SignUpAsync(string cpf, string fullName = "Pessoa Cadastrada Fictícia")
    {
        using var anonymous = fixture.CreateAnonymousClient();
        (await anonymous.PostAsJsonAsync(await fixture.SignUpPathAsync(), new
        {
            fullName, cpf, phone = "(96) 99999-0000", postalCode = "68900-000", street = "Rua Fictícia", number = "1",
            district = "Centro", city = "Macapá", state = "AP", consentAccepted = true,
        })).EnsureSuccessStatusCode();
    }

    private static Task<HttpResponseMessage> ImportAsync(HttpClient client, string name, string cpf) =>
        Upload(client, Encoding.UTF8.GetBytes($"Nome;CPF\r\n{name};{cpf}\r\n"), "lista.csv");

    private static async Task<JsonElement[]> BaseAsync(HttpClient client, string query) =>
        (await client.GetFromJsonAsync<JsonElement>($"/api/v1/collaborators?{query}")).GetProperty("items").EnumerateArray().ToArray();

    private static async Task<HttpResponseMessage> Upload(HttpClient client, byte[] content, string fileName)
    {
        using var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(content);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        form.Add(file, "file", fileName);
        return await client.PostAsync("/api/v1/collaborators/import", form);
    }

    private static byte[] Xlsx(Action<IXLWorksheet> fill)
    {
        using var workbook = new XLWorkbook();
        fill(workbook.AddWorksheet("Plan1"));
        using var output = new MemoryStream();
        workbook.SaveAs(output);
        return output.ToArray();
    }

    /// <summary>CPF fictício válido com exatamente um zero à esquerda (vira 10 dígitos quando gravado como número).</summary>
    private static string LeadingZeroCpf()
    {
        var unique = TestData.NewCpf();
        var baseDigits = "09" + unique[2..9];
        var withFirst = baseDigits + CheckDigit(baseDigits);
        return withFirst + CheckDigit(withFirst);
    }

    private static int CheckDigit(string digits)
    {
        var sum = 0;
        for (var i = 0; i < digits.Length; i++)
            sum += (digits[i] - '0') * (digits.Length + 1 - i);
        var remainder = sum % 11;
        return remainder < 2 ? 0 : 11 - remainder;
    }
}
