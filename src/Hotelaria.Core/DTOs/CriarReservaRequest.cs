namespace Hotelaria.Core.DTOs
{
    public record CriarReservaRequest(
        Guid HospedeId,
        Guid QuartoId,
        DateOnly DataEntrada,
        DateOnly DataSaida,
        int QuantidadeHospedes);
}
