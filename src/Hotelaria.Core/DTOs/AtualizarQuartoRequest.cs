using Hotelaria.Core.Enums;

namespace Hotelaria.Core.DTOs
{
    public record AtualizarQuartoRequest(TipoQuarto Tipo, int Capacidade, decimal ValorDiaria);
}
