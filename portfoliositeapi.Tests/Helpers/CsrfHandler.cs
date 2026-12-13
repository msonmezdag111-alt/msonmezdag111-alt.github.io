using System.Net.Http.Json;

namespace portfoliositeapi.Tests.Helpers;

/// <summary>
/// Doet in de tests wat de React-app doet: vóór elk schrijvend verzoek (POST, PUT, PATCH, DELETE)
/// een CSRF-token ophalen via GET /antiforgery/token en dat meesturen in de header X-XSRF-TOKEN.
/// Het token wordt elke keer opnieuw opgehaald, omdat het hoort bij de gebruiker van dat moment
/// (anoniem vóór de login, aangemeld erna).
/// </summary>
public sealed class CsrfHandler : DelegatingHandler
{
    private static readonly HttpMethod[] Schrijvend = [HttpMethod.Post, HttpMethod.Put, HttpMethod.Patch, HttpMethod.Delete];

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (Schrijvend.Contains(request.Method) && !request.Headers.Contains("X-XSRF-TOKEN"))
        {
            using var tokenRequest = new HttpRequestMessage(HttpMethod.Get, new Uri(request.RequestUri!, "/antiforgery/token"));
            using var tokenResponse = await base.SendAsync(tokenRequest, cancellationToken);
            tokenResponse.EnsureSuccessStatusCode();

            var antwoord = await tokenResponse.Content.ReadFromJsonAsync<TokenAntwoord>(cancellationToken);
            request.Headers.Add("X-XSRF-TOKEN", antwoord!.Token);
        }

        return await base.SendAsync(request, cancellationToken);
    }

    private sealed record TokenAntwoord(string Token);
}
