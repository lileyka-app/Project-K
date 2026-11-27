using MediatR;
using ProjectK.BusinessLogic.Modules.IdentityModule.Features.SavedAccount;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.IdentityModule;

namespace ProjectK.API.Security;

/// <summary>
/// The sessions this browser keeps for the accounts it is signed in to but not using. Scoped like
/// the refresh cookie and just as unreadable to scripts: each value in it is a refresh token.
/// <para>
/// Always <c>Secure</c>, unlike the refresh cookie: it holds other accounts' sessions, so it never
/// travels over plain HTTP. Browsers treat <c>localhost</c> as secure, so local development keeps
/// working; a self-hosted instance served over plain HTTP elsewhere simply keeps no other accounts.
/// </para>
/// </summary>
public static class SavedSessionsCookie
{
    public const string Name = "savedSessions";
    private const char Separator = ',';

    public static void Write(HttpContext context, IReadOnlyCollection<SavedSessionModel> sessions)
    {
        if (sessions.Count == 0)
        {
            Delete(context);
            return;
        }

        context.Response.Cookies.Append(Name, string.Join(Separator, sessions.Select(session => session.Token)), new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = AuthCookie.SameSiteFor(context.Request),
            Expires = sessions.Max(session => session.ExpiresAtUtc),
            Path = AuthCookie.Path
        });
    }

    public static void Delete(HttpContext context)
    {
        context.Response.Cookies.Delete(Name, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = AuthCookie.SameSiteFor(context.Request),
            Path = AuthCookie.Path
        });
    }

    /// <summary>The kept tokens, oldest first.</summary>
    public static List<string> Read(HttpRequest request)
    {
        return request.Cookies.TryGetValue(Name, out var value) && !string.IsNullOrWhiteSpace(value)
            ? value.Split(Separator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList()
            : [];
    }

    /// <summary>
    /// On a sign-in that adds an account, keeps the session the browser was using so the person can
    /// switch back to it. Read from the request before the new refresh cookie replaces it.
    /// </summary>
    public static async Task KeepPreviousAsync(HttpContext context, ISender mediator, bool addAccount, Guid signedInUserKey)
    {
        var previous = RefreshTokenCookie.Read(context.Request);
        if (!addAccount || previous.Count == 0)
        {
            return;
        }

        var saved = await mediator.Send(new AddSavedAccountCommand(Read(context.Request), previous, signedInUserKey));
        if (saved.Type == ResultType.Success && saved.Data is not null)
        {
            Write(context, saved.Data);
        }
    }
}
