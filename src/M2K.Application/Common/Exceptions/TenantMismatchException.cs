namespace M2K.Application.Common.Exceptions;

public class TenantMismatchException : Exception
{
    public Guid ExpectedTenantId { get; }
    public Guid ActualTenantId { get; }

    public TenantMismatchException(Guid expected, Guid actual)
        : base($"Incompatibilidade de Tenant. Esperado: {expected}, Recebido: {actual}.")
    {
        ExpectedTenantId = expected;
        ActualTenantId = actual;
    }
}
