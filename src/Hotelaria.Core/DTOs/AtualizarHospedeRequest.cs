namespace Hotelaria.Core.DTOs
{
    // PATCH: todos os campos são opcionais; o que não vier mantém o valor atual
    public record AtualizarHospedeRequest(string? Nome, string? Email, string? Telefone);
}
