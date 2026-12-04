using System.Net;
using Hotelaria.Core.DTOs;
using Xunit;

namespace Hotelaria.Tests.Api;

public class HospedesApiTests : ApiTestBase
{
    [Fact]
    public async Task Post_RetornaHospedeCriadoELocalizacao()
    {
        using var resposta = await EnviarAsync(HttpMethod.Post, "/api/hospedes",
            new CriarHospedeRequest("Hóspede Teste", "123.456.789-01", "teste@example.com", "11900000000"));

        var hospede = await LerAsync<HospedeResponse>(resposta, HttpStatusCode.Created);

        Assert.Equal("12345678901", hospede.Cpf);
        Assert.EndsWith($"/api/hospedes/{hospede.Id}", resposta.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task GetLista_RetornaHospedeCadastrado()
    {
        var hospede = await CadastrarHospedeAsync();

        using var resposta = await Cliente.GetAsync("/api/hospedes");

        Assert.Equal(hospede, Assert.Single(await LerAsync<HospedeResponse[]>(resposta, HttpStatusCode.OK)));
    }

    [Fact]
    public async Task GetPorId_RetornaHospedeCadastrado()
    {
        var hospede = await CadastrarHospedeAsync();

        using var resposta = await Cliente.GetAsync($"/api/hospedes/{hospede.Id}");

        Assert.Equal(hospede, await LerAsync<HospedeResponse>(resposta, HttpStatusCode.OK));
    }

    [Fact]
    public async Task Patch_PreservaCamposOmitidos()
    {
        var hospede = await CadastrarHospedeAsync();

        using var resposta = await EnviarAsync(HttpMethod.Patch, $"/api/hospedes/{hospede.Id}",
            new { email = "novo@example.com" });

        Assert.Equal(hospede with { Email = "novo@example.com" },
            await LerAsync<HospedeResponse>(resposta, HttpStatusCode.OK));
    }

    [Fact]
    public async Task Delete_Retorna204ERemoveHospede()
    {
        var hospede = await CadastrarHospedeAsync();

        using var resposta = await Cliente.DeleteAsync($"/api/hospedes/{hospede.Id}");
        using var consulta = await Cliente.GetAsync($"/api/hospedes/{hospede.Id}");

        Assert.Equal(HttpStatusCode.NoContent, resposta.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, consulta.StatusCode);
    }
}
