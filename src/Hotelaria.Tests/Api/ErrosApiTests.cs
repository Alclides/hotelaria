using System.Net;
using System.Text;
using System.Text.Json;
using Hotelaria.Core.Common;
using Hotelaria.Core.DTOs;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Hotelaria.Tests.Api;

public class ErrosApiTests : ApiTestBase
{
    [Fact]
    public async Task Post_RecusaJsonMalformado()
    {
        using var corpo = new StringContent("{", Encoding.UTF8, "application/json");

        using var resposta = await Cliente.PostAsync("/api/hospedes", corpo);

        var mensagem = await VerificarErroAsync(resposta, HttpStatusCode.BadRequest);
        Assert.Equal("Envie um corpo de requisição válido em JSON.", mensagem);
    }

    [Fact]
    public async Task Post_RecusaCorpoEmFormatoNaoSuportado()
    {
        using var corpo = new StringContent("texto", Encoding.UTF8, "text/plain");

        using var resposta = await Cliente.PostAsync("/api/hospedes", corpo);

        var mensagem = await VerificarErroAsync(resposta, HttpStatusCode.UnsupportedMediaType);
        Assert.Equal("Envie o corpo da requisição no formato application/json.", mensagem);
    }

    [Fact]
    public async Task Post_RecusaCampoObrigatorioAusente()
    {
        using var resposta = await EnviarAsync(HttpMethod.Post, "/api/hospedes",
            new { cpf = "12345678909", email = "teste@example.com", telefone = "11900000000" });

        await VerificarErroDeCampoAsync(resposta, "Nome");
    }

    [Theory]
    [InlineData("12345678917")]
    [InlineData("123.456.789-01")]
    [InlineData("11111111111")]
    public async Task Post_RecusaCpfInvalido(string cpf)
    {
        using var resposta = await EnviarAsync(HttpMethod.Post, "/api/hospedes",
            new CriarHospedeRequest("Hóspede Teste", cpf, "teste@example.com", "11900000000"));

        var mensagem = await VerificarErroAsync(resposta, HttpStatusCode.BadRequest);
        Assert.Equal("CPF inválido.", mensagem);
    }

    [Fact]
    public async Task Post_RecusaDataQueNaoExiste()
    {
        var pedido = new
        {
            hospedeId = Guid.NewGuid(),
            quartoId = Guid.NewGuid(),
            dataEntrada = "2099-02-30",
            dataSaida = "2099-03-02",
            quantidadeHospedes = 1
        };

        using var resposta = await EnviarAsync(HttpMethod.Post, "/api/reservas", pedido);

        await VerificarErroDeCampoAsync(resposta, "dataEntrada");
    }

    [Fact]
    public async Task Post_RecusaTipoDeQuartoDesconhecidoNoJson()
    {
        using var resposta = await EnviarAsync(HttpMethod.Post, "/api/quartos",
            new { numero = 101, tipo = "Inexistente", capacidade = 1, valorDiaria = 150m });

        await VerificarErroDeCampoAsync(resposta, "tipo");
    }

    [Fact]
    public async Task Get_Retorna404QuandoRotaNaoAceitaOFormatoDoId()
    {
        using var resposta = await Cliente.GetAsync("/api/quartos/id-invalido");

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
    }

    [Fact]
    public async Task Get_RetornaErro404ParaIdValidoInexistente()
    {
        var id = Guid.NewGuid();
        using var resposta = await Cliente.GetAsync($"/api/quartos/{id}");

        var mensagem = await VerificarErroAsync(resposta, HttpStatusCode.NotFound);
        Assert.Equal($"Não encontramos nenhum registro de quarto com o ID '{id}'.", mensagem);
    }

    [Fact]
    public async Task Post_RetornaErro400QuandoReservaSobrepoePeriodoOcupado()
    {
        var reserva = await CadastrarReservaAsync();
        var pedido = new CriarReservaRequest(reserva.HospedeId, reserva.QuartoId, reserva.DataEntrada, reserva.DataSaida, 1);

        using var resposta = await EnviarAsync(HttpMethod.Post, "/api/reservas", pedido);

        var mensagem = await VerificarErroAsync(resposta, HttpStatusCode.BadRequest);
        Assert.Equal("O quarto já está reservado neste período.", mensagem);

        using var consulta = await Cliente.GetAsync("/api/reservas");
        var pagina = await LerAsync<ResultadoPaginado<ReservaResponse>>(consulta, HttpStatusCode.OK);
        Assert.Equal(reserva, Assert.Single(pagina.Itens));
    }

    [Fact]
    public async Task Get_Retorna500QuandoBancoDeTesteFalha()
    {
        await using (var contexto = CriarContexto())
            await contexto.Database.ExecuteSqlRawAsync("DROP TABLE \"Reservas\"");

        using var resposta = await Cliente.GetAsync("/api/reservas");

        var mensagem = await VerificarErroAsync(resposta, HttpStatusCode.InternalServerError);
        Assert.Equal("Não foi possível consultar a lista de reservas.", mensagem);
    }

    private static async Task<string?> VerificarErroAsync(HttpResponseMessage resposta, HttpStatusCode status)
    {
        Assert.Equal("application/json", resposta.Content.Headers.ContentType?.MediaType);
        var erro = await LerAsync<JsonElement>(resposta, status);
        Assert.Equal(2, erro.EnumerateObject().Count());
        Assert.Equal((int)status, erro.GetProperty("codigo").GetInt32());
        return erro.GetProperty("mensagem").GetString();
    }

    private static async Task VerificarErroDeCampoAsync(HttpResponseMessage resposta, string campo)
    {
        var mensagem = await VerificarErroAsync(resposta, HttpStatusCode.BadRequest);
        Assert.Equal($"Confira os campos obrigatórios ou inválidos: {campo}.", mensagem);
    }
}
