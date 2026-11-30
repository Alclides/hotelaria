using Hotelaria.Core.Enums;
using Hotelaria.Core.Model;

namespace Hotelaria.Core.DTOs
{
    public record QuartoResponse(Guid Id, int Numero, TipoQuarto Tipo, int Capacidade, decimal ValorDiaria, bool Ativo)
    {
        public static QuartoResponse De(Quarto q) =>
            new(q.Id, q.Numero, q.Tipo, q.Capacidade, q.ValorDiaria, q.Ativo);
    }
}
