using System;
using System.Collections.Generic;
using System.Text;

namespace Hotelaria.Core.Common
{
    public class NaoEncontradoException(string entidade, Guid id)
        : Exception($"Não encontramos nenhum registro de {entidade.ToLowerInvariant()} com o ID '{id}'.");
}
