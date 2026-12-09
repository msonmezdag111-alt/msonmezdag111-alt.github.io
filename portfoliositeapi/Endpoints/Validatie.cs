namespace portfoliositeapi.Endpoints;

public static class Validatie
{
    public const int MaxTitel = 100;
    public const int MaxCategorie = 50;

    public static Dictionary<string, string[]> Project(string? titel, string? beschrijving, string? categorie, string? gitHubUrl)
    {
        var fouten = new Dictionary<string, string[]>();

        ControleerTitel(fouten, titel);

        if (string.IsNullOrWhiteSpace(beschrijving))
            fouten["beschrijving"] = ["Vul een beschrijving in."];

        if (categorie is { Length: > MaxCategorie })
            fouten["categorie"] = [$"De categorie mag maximaal {MaxCategorie} tekens zijn."];

        if (!string.IsNullOrWhiteSpace(gitHubUrl) &&
            !(Uri.TryCreate(gitHubUrl, UriKind.Absolute, out var uri) &&
              (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)))
            fouten["gitHubUrl"] = ["Vul een geldig webadres in dat begint met http:// of https://."];

        return fouten;
    }

    public static Dictionary<string, string[]> Blogpost(string? titel, string? inhoud)
    {
        var fouten = new Dictionary<string, string[]>();

        ControleerTitel(fouten, titel);

        if (string.IsNullOrWhiteSpace(inhoud))
            fouten["inhoud"] = ["Vul de inhoud van de blogpost in."];

        return fouten;
    }

    private static void ControleerTitel(Dictionary<string, string[]> fouten, string? titel)
    {
        if (string.IsNullOrWhiteSpace(titel))
            fouten["titel"] = ["Vul een titel in."];
        else if (titel.Length > MaxTitel)
            fouten["titel"] = [$"De titel mag maximaal {MaxTitel} tekens zijn."];
    }
}
