namespace M2K.Application.Common.Interfaces;

public record ZipAddress(string Street, string District, string City, string State);

/// <summary>Resolves a Brazilian ZIP code (CEP) into street, district, city and state. Null when unknown or unreachable.</summary>
public interface IZipAddressLookup
{
    Task<ZipAddress?> LookupAsync(string zip, CancellationToken cancellationToken);
}
