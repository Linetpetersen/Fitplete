using System.Security.Claims;
using Fitplete.Mobile.Models;
using Microsoft.AspNetCore.Components.Authorization;

namespace Fitplete.Mobile.Services;

public sealed class MobileAuthenticationStateProvider : AuthenticationStateProvider, IDisposable
{
    private readonly AccountApiService _account;

    public MobileAuthenticationStateProvider(AccountApiService account)
    {
        _account = account;
        _account.StateChanged += HandleStateChanged;
    }

    public override Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        UserProfile? user = _account.CurrentUser;
        ClaimsIdentity identity;

        if (user is null)
        {
            identity = new ClaimsIdentity();
        }
        else
        {
            Claim[] claims =
            [
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.UserName)
            ];

            identity = new ClaimsIdentity(claims, "Fitplete");
        }

        var principal = new ClaimsPrincipal(identity);
        return Task.FromResult(new AuthenticationState(principal));
    }

    private void HandleStateChanged()
    {
        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
    }

    public void Dispose() => _account.StateChanged -= HandleStateChanged;
}
