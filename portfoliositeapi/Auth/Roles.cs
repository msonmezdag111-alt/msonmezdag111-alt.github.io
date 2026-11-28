namespace portfoliositeapi.Auth;

/// <summary>
/// Namen van de rollen die in de database (tabel AspNetRoles) staan.
/// </summary>
public static class Roles
{
    public const string Gast = "Gast";
    public const string Editor = "Editor";
    public const string Admin = "Admin";

    public static readonly string[] Alle = [Gast, Editor, Admin];
}
