using Hotelaria.Core.Enums;

namespace Hotelaria.Core.DTOs
{
    public record CriarQuartoRequest(int Numero, TipoQuarto Tipo, int Capacidade, decimal ValorDiaria);
}
