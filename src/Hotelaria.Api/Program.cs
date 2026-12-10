using System.Text.Json.Serialization;
using Hotelaria.Api;
using Hotelaria.Api.DTOs;
using Hotelaria.Core.Interfaces;
using Hotelaria.Core.Services;
using Hotelaria.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;

var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    WebRootPath = "frontend"
});

builder.Logging.ClearProviders();
builder.Logging.AddSimpleConsole(options =>
{
    options.SingleLine = true;
    options.TimestampFormat = "yyyy-MM-dd HH:mm:ss'Z' ";
    options.UseUtcTimestamp = true;
});

builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var campos = context.ModelState
                .Where(campo => campo.Value?.Errors.Count > 0)
                .Select(campo => campo.Key)
                .Where(campo => campo is not ("" or "$" or "request"))
                .Select(campo => campo.StartsWith("$.", StringComparison.Ordinal) ? campo[2..] : campo)
                .Distinct();
            var camposInvalidos = string.Join(", ", campos);
            var mensagem = camposInvalidos.Length == 0
                ? "Envie um corpo de requisição válido em JSON."
                : $"Confira os campos obrigatórios ou inválidos: {camposInvalidos}.";

            return new BadRequestObjectResult(new ErroResponse(StatusCodes.Status400BadRequest, mensagem));
        };
    });
builder.Services.AddSingleton<IClientErrorFactory, RespostasDeErroDoMvc>();
builder.Services.AddRazorPages(options =>
{
    options.Conventions.AddPageRoute("/Hospedes", "");
    options.Conventions.AddPageRoute("/Hospedes", "index.html");
});
builder.Services.AddOpenApi();

builder.Services.AddScoped<IHospedeService, HospedeService>();
builder.Services.AddScoped<IQuartoService, QuartoService>();
builder.Services.AddScoped<IReservaService, ReservaService>();

var connectionString = builder.Configuration.GetConnectionString("Hotelaria")
    ?? throw new InvalidOperationException("Connection string 'Hotelaria' não encontrada no appsettings.json.");

builder.Services.AddInfrastructure(connectionString);

var app = builder.Build();

app.UseRouting();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "Hotelaria API v1");
    });
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseAuthorization();

app.MapControllers();
app.MapRazorPages();

app.Run();
