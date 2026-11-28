using Microsoft.AspNetCore.Authorization;

namespace portfoliositeapi.Auth;

/// <summary>
/// Autorisatie-policies. Elke policy noemt expliciet welke rollen toegang hebben.
/// </summary>
public static class Policies
{
    /// <summary>Iedere aangemelde gebruiker met een van de bekende rollen.</summary>
    public const string Gast = "Gast";

    /// <summary>Mag projecten en blogposts aanmaken, wijzigen en verwijderen.</summary>
    public const string Editor = "Editor";

    /// <summary>Mag gebruikers beheren.</summary>
    public const string Admin = "Admin";

    public static AuthorizationBuilder AddPortfolioPolicies(this AuthorizationBuilder builder)
    {
        return builder
            .AddPolicy(Gast, policy => policy.RequireRole(Roles.Gast, Roles.Editor, Roles.Admin))
            // Admin erft alles van editor en heeft ook zijn eigen afzonderlijke rechten
            .AddPolicy(Editor, policy => policy.RequireRole(Roles.Editor, Roles.Admin))
            .AddPolicy(Admin, policy => policy.RequireRole(Roles.Admin));
    }
}
