using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using portfoliositeapi.Auth;
using portfoliositeapi.DTOs;

namespace portfoliositeapi.Endpoints;
public class AuthEndpoints
{
    public AuthEndpoints(WebApplication app)
    {
        var auth = app.MapGroup("/auth").WithTags("Auth");

        // POST /auth/register: maakt een gebruiker aan en geeft hem de rol Gast.
        auth.MapPost("/register", async (RegisterDto dto, UserManager<IdentityUser> userManager) =>
        {
            var user = new IdentityUser
            {
                UserName = dto.Email,
                Email = dto.Email
            };

            var result = await userManager.CreateAsync(user, dto.Wachtwoord ?? "");

            if (!result.Succeeded)
                return Results.ValidationProblem(NaarFoutmeldingen(result));

            var rolResult = await userManager.AddToRoleAsync(user, Roles.Gast);

            if (!rolResult.Succeeded)
            {
                // Geen gebruiker zonder rol achterlaten.
                await userManager.DeleteAsync(user);
                return Results.Problem("De rol Gast kon niet worden toegekend.", statusCode: StatusCodes.Status500InternalServerError);
            }

            return Results.Created("/auth/me", new GebruikerDto
            {
                Email = user.Email!,
                Rollen = [Roles.Gast]
            });
        });

        // POST /auth/login: controleert het wachtwoord en zet het authenticatiecookie.
        auth.MapPost("/login", async (
            LoginDto dto,
            SignInManager<IdentityUser> signInManager,
            UserManager<IdentityUser> userManager) =>
        {
            if (string.IsNullOrWhiteSpace(dto.Email) || string.IsNullOrEmpty(dto.Wachtwoord))
                return Results.Unauthorized();

            // UserName is gelijk aan het e-mailadres (zie /register).
            var result = await signInManager.PasswordSignInAsync(
                dto.Email, dto.Wachtwoord, isPersistent: false, lockoutOnFailure: true);

            if (!result.Succeeded)
                return Results.Unauthorized();

            var user = await userManager.FindByNameAsync(dto.Email);
            var rollen = await userManager.GetRolesAsync(user!);

            return Results.Ok(new GebruikerDto
            {
                Email = user!.Email!,
                Rollen = rollen.ToList()
            });
        });

        // POST /auth/logout: verwijdert het cookie.
        auth.MapPost("/logout", async (SignInManager<IdentityUser> signInManager) =>
        {
            await signInManager.SignOutAsync();
            return Results.NoContent();
        }).RequireAuthorization();

        // GET /auth/me: laat zien welke rollen in het huidige cookie staan.
        // Handig voor de latere SPA en om te zien dat een rolwijziging pas na opnieuw inloggen zichtbaar is.
        auth.MapGet("/me", (ClaimsPrincipal user) => Results.Ok(new GebruikerDto
        {
            Email = user.Identity?.Name ?? "",
            Rollen = user.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList()
        })).RequireAuthorization(Policies.Gast);
    }

    private static Dictionary<string, string[]> NaarFoutmeldingen(IdentityResult result)
    {
        return result.Errors
            .GroupBy(e => e.Code)
            .ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray());
    }
}
