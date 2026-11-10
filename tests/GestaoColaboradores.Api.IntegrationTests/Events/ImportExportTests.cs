using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using ClosedXML.Excel;

namespace GestaoColaboradores.Api.IntegrationTests.Events;

[Collection(ApiCollection.Name)]
public sealed class ImportExportTests(ApiFixture fixture)
{
    [Fact]
    public async Task Xlsx_import_creates_members_without_role_and_reports_invalid_and_duplicates()
    {
        using var client = fixture.Api.CreateClient();
        var eventId = (await TestData.CreateEventAsync(client)).Id();
        var existing = TestData.NewCpf();
        await TestData.AddStaffAsync(client, eventId, new { fullName = "Já Cadastrada", cpf = existing });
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

        var response = await Upload(client, eventId, file, "planilha.xlsx");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(3, result.GetProperty("imported").GetInt32());
        Assert.Equal(2, result.GetProperty("skipped").GetInt32());
        Assert.Equal(2, result.GetProperty("invalid").GetInt32());
        var issueRows = result.GetProperty("issues").EnumerateArray().Select(i => i.GetProperty("row").GetInt32()).Order().ToArray();
        Assert.Equal([5, 6, 7, 8], issueRows);

        var withoutRole = await client.GetFromJsonAsync<JsonElement>($"/api/v1/events/{eventId}/staff?withoutRole=true");
        var names = withoutRole.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("fullName").GetString()).ToHashSet();
        Assert.Contains("Pessoa Mascarada", names);
        Assert.Contains("Pessoa Numérica", names);
        var numericMember = withoutRole.GetProperty("items").EnumerateArray().Single(i => i.GetProperty("fullName").GetString() == "Pessoa Numérica");
        Assert.Equal(numeric, numericMember.GetProperty("cpf").GetString());
        Assert.Equal("Pending", numericMember.GetProperty("attendance").GetString());
    }

    [Fact]
    public async Task Csv_import_with_semicolon_and_latin1_is_accepted()
    {
        using var client = fixture.Api.CreateClient();
        var eventId = (await TestData.CreateEventAsync(client)).Id();
        var cpf = TestData.NewCpf();
        var csv = $"Nome;CPF\r\n\"Conceição, da Silva\";{TestData.Masked(cpf)}\r\n";

        var response = await Upload(client, eventId, Encoding.Latin1.GetBytes(csv), "lista.csv");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(1, (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("imported").GetInt32());
        var list = await client.GetFromJsonAsync<JsonElement>($"/api/v1/events/{eventId}/staff");
        Assert.Equal("Conceição, da Silva", list.GetProperty("items")[0].GetProperty("fullName").GetString());
    }

    [Theory]
    [InlineData("lista.txt", "Formato não suportado. Envie um arquivo .xlsx ou .csv.")]
    [InlineData("quebrado.xlsx", "Não foi possível ler o arquivo. Verifique se é uma planilha .xlsx ou um .csv válido.")]
    public async Task Unsupported_or_corrupted_file_returns_400(string fileName, string message)
    {
        using var client = fixture.Api.CreateClient();
        var eventId = (await TestData.CreateEventAsync(client)).Id();

        var response = await Upload(client, eventId, Encoding.UTF8.GetBytes("não é uma planilha"), fileName);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(message, (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("detail").GetString());
    }

    [Fact]
    public async Task Export_returns_xlsx_with_all_members_and_summary()
    {
        using var client = fixture.Api.CreateClient();
        var eventId = (await TestData.CreateEventAsync(client, "ENEM Exportação")).Id();
        var role = await TestData.CreateRoleAsync(client, "Fiscal de sala");
        var cpf = TestData.NewCpf();
        var member = await (await TestData.AddStaffAsync(client, eventId, new { fullName = "Pessoa Exportada", cpf, roleId = role.Id(), room = "101", notes = "não vai" }))
            .Content.ReadFromJsonAsync<JsonElement>();
        await client.PutAsJsonAsync($"/api/v1/events/{eventId}/staff/{member.Id()}/allocation", new { allocated = true, expectedVersion = member.GetProperty("version").GetGuid() });
        await TestData.AddStaffAsync(client, eventId, new { fullName = "Pessoa Sem Função", cpf = TestData.NewCpf() });

        var response = await client.GetAsync($"/api/v1/events/{eventId}/staff/export");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("colaboradores-enem-exportacao-2026-11-08.xlsx", response.Content.Headers.ContentDisposition?.FileNameStar ?? response.Content.Headers.ContentDisposition?.FileName);
        using var workbook = new XLWorkbook(await response.Content.ReadAsStreamAsync());
        var sheet = workbook.Worksheet("Colaboradores");
        Assert.Equal("Sala", sheet.Cell(1, 1).GetString());
        Assert.Equal(["101", "Pessoa Exportada", TestData.Masked(cpf), role.GetProperty("name").GetString(), "Pendente", "Sim", "não vai"],
            Enumerable.Range(1, 7).Select(c => sheet.Cell(2, c).GetString()));
        Assert.Equal("Sem função", sheet.Cell(3, 4).GetString());
        Assert.Equal("ENEM Exportação", workbook.Worksheet("Resumo").Cell(1, 2).GetString());
    }

    private static async Task<HttpResponseMessage> Upload(HttpClient client, Guid eventId, byte[] content, string fileName)
    {
        using var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(content);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        form.Add(file, "file", fileName);
        return await client.PostAsync($"/api/v1/events/{eventId}/staff/import", form);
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
