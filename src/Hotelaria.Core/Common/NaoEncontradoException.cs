using System;

namespace Hotelaria.Core.Common
{
    public class NaoEncontradoException : Exception
    {
        public NaoEncontradoException(string message) : base(message)
        {
        }
    }
}
