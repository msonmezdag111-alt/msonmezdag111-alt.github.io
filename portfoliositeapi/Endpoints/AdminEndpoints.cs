using Microsoft.AspNetCore.Identity;
using portfoliositeapi.Auth;

namespace portfoliositeapi.Endpoints;
public class AdminEndpoints
{
    public AdminEndpoints(WebApplication app)
    {
        var admin = app.MapGroup("/admin")
            .WithTags("Admin")
            .RequireAuthorization(Policies.Admin);

        // POST /admin/gebruikers/{email}/editor
        admin.MapPost("/gebruikers/{email}/editor", async (string email, UserManager<IdentityUser> userManager) =>
        {
            var user = await userManager.FindByEmailAsync(email);

            if (user == null)
                return Results.NotFound();

            if (!await userManager.IsInRoleAsync(user, Roles.Editor))
            {
                var result = await userManager.AddToRoleAsync(user, Roles.Editor);

                if (!result.Succeeded)
                    return Results.ValidationProblem(result.Errors
                        .GroupBy(e => e.Code)
                        .ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray()));

                // het oude cookie van deze gebruiker wordt bij de
                // volgende controle ongeldig. De nieuwe rol staat pas in het cookie na opnieuw inloggen.
                await userManager.UpdateSecurityStampAsync(user);
            }

            return Results.NoContent();
        });
    }
}
