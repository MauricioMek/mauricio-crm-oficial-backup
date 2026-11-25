namespace M2K.Application.Common.Exceptions;

public class NotFoundException : Exception
{
    public NotFoundException(string message) : base(message) { }

    public NotFoundException(string entityName, object key)
        : base($"Entidade '{entityName}' com identificador ({key}) não foi encontrada.") { }
}
