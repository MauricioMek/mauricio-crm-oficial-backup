using M2K.Domain.Enums;

namespace M2K.Application.Features.Products;

/// <summary>Maps the service modalities between the API names ("presencial", "online", "domicilio") and the flags stored on the product.</summary>
public static class ServiceModalityMap
{
    public static string? Key(string? name)
    {
        var key = (name ?? string.Empty).Trim().ToLowerInvariant();
        return key switch
        {
            "presencial" or "in_person" or "inperson" => "presencial",
            "online" => "online",
            "domicilio" or "domicílio" or "home" => "domicilio",
            _ => null
        };
    }

    public static string[] ToNames(ServiceModality modalities)
    {
        var names = new List<string>(3);
        if (modalities.HasFlag(ServiceModality.InPerson)) names.Add("presencial");
        if (modalities.HasFlag(ServiceModality.Online)) names.Add("online");
        if (modalities.HasFlag(ServiceModality.Home)) names.Add("domicilio");
        return names.ToArray();
    }

    public static ServiceModality ToFlag(string key) => key switch
    {
        "online" => ServiceModality.Online,
        "domicilio" => ServiceModality.Home,
        _ => ServiceModality.InPerson
    };

    /// <summary>Parses a list of modality names. An unknown name is an error; an empty list gives None.</summary>
    public static bool TryParse(IEnumerable<string>? names, out ServiceModality flags, out string? error)
    {
        flags = ServiceModality.None;
        error = null;
        foreach (var name in names ?? [])
        {
            var key = Key(name);
            if (key is null)
            {
                error = "Modalidade inválida. Use presencial, online ou domicílio.";
                return false;
            }

            flags |= ToFlag(key);
        }

        return true;
    }
}
