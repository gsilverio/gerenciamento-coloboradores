using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ClosedXML.Excel;

namespace GestaoColaboradores.Api.IntegrationTests.Events;

[Collection(ApiCollection.Name)]
public sealed class ExportTests(ApiFixture fixture)
{
    [Fact]
    public async Task Export_returns_xlsx_with_all_members_and_summary()
    {
        using var client = fixture.CreateClient();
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
}
