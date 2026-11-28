/*
    Ken een rol (Editor of Admin) toe aan een bestaande gebruiker in de lokale database.

    Gebruik:
      1. Registreer de gebruiker eerst via POST /auth/register (hij krijgt dan de rol Gast).
      2. Vul hieronder het e-mailadres en de rol in.
      3. Voer het script uit, bijvoorbeeld:
           sqlcmd -S localhost -d ByteForgeDb -E -i scripts/ken-rol-toe.sql
         of open het in Rider / SSMS / Azure Data Studio en voer het uit.
      4. De gebruiker moet daarna OPNIEUW INLOGGEN: de rollen staan in het cookie
         dat bij het inloggen is uitgegeven.

    Er staan geen wachtwoorden in dit script.
*/

DECLARE @Email nvarchar(256) = N'vul-hier-het-emailadres-in@example.com';
DECLARE @Rol   nvarchar(256) = N'Editor';   -- 'Editor' of 'Admin'

DECLARE @UserId nvarchar(450) = (SELECT Id FROM AspNetUsers WHERE NormalizedEmail = UPPER(@Email));
DECLARE @RoleId nvarchar(450) = (SELECT Id FROM AspNetRoles WHERE NormalizedName = UPPER(@Rol));

IF @UserId IS NULL
    THROW 50001, 'Gebruiker niet gevonden. Registreer eerst via /auth/register.', 1;

IF @RoleId IS NULL
    THROW 50002, 'Rol niet gevonden. Gebruik Gast, Editor of Admin en controleer of de migraties zijn uitgevoerd.', 1;

IF NOT EXISTS (SELECT 1 FROM AspNetUserRoles WHERE UserId = @UserId AND RoleId = @RoleId)
    INSERT INTO AspNetUserRoles (UserId, RoleId) VALUES (@UserId, @RoleId);

-- Nieuwe security stamp: een oud cookie van deze gebruiker wordt bij de volgende controle ongeldig.
UPDATE AspNetUsers SET SecurityStamp = CONVERT(nvarchar(36), NEWID()) WHERE Id = @UserId;

-- Controle
SELECT u.Email, r.Name AS Rol
FROM AspNetUsers u
JOIN AspNetUserRoles ur ON ur.UserId = u.Id
JOIN AspNetRoles r ON r.Id = ur.RoleId
WHERE u.Id = @UserId;
