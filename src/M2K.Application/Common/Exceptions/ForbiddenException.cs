namespace M2K.Application.Common.Exceptions;

public class ForbiddenException : Exception
{
    public ForbiddenException(string message = "Acesso negado para o recurso solicitado.") : base(message) { }
}
