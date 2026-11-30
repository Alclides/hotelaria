using Hotelaria.Core.Model;

namespace Hotelaria.Core.DTOs
{
    public record HospedeResponse(Guid Id, string Nome, string Cpf, string Email, string Telefone)
    {
        public static HospedeResponse De(Hospede h) =>
            new(h.Id, h.Nome, h.Cpf, h.Email, h.Telefone);
    }
}
