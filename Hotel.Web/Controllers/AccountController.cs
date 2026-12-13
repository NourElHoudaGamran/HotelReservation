using System.Security.Claims;
using System.Net;
using Hotel.Data.Models.Enums;
using HotelAuthenticationService = Hotel.Data.Services.AuthenticationService;
using Hotel.Web.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Logging;

namespace Hotel.Web.Controllers;

public class AccountController(HotelAuthenticationService authenticationService,
    Hotel.Data.Services.ClientManagementService clientProfiles, ILogger<AccountController> logger) : Controller
{
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null) => View(new LoginViewModel { ReturnUrl = returnUrl });

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken, EnableRateLimiting("account")]
    public async Task<IActionResult> Login(LoginViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return View(model);

        var result = await authenticationService.AuthenticateAsync(model.Email, model.Password,
            RoleUtilisateur.Client, cancellationToken);
        if (!result.IsAuthenticated)
        {
            ModelState.AddModelError(string.Empty, "Email ou mot de passe incorrect.");
            return View(model);
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, result.UserId!.Value.ToString()),
            new(ClaimTypes.Name, $"{result.Prenom} {result.Nom}"),
            new(ClaimTypes.Email, result.Email!),
            new(ClaimTypes.Role, result.Role!.Value.ToString())
        };
        await HttpContext.SignInAsync("HotelCookie", new ClaimsPrincipal(
            new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)));

        return LocalRedirect(Url.IsLocalUrl(model.ReturnUrl) ? model.ReturnUrl! : Url.Action("Index", "Home")!);
    }

    [AllowAnonymous]
    public IActionResult Register() => View(new RegisterViewModel());

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken, EnableRateLimiting("account")]
    public async Task<IActionResult> Register(RegisterViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return View(model);

        var result = await authenticationService.RegisterClientAsync(
            new Hotel.Data.Services.RegisterClientRequest(model.Nom, model.Prenom, model.Email, model.Password, model.Telephone),
            cancellationToken,
            allowExistingClientActivation: HttpContext.Connection.RemoteIpAddress is { } remoteAddress &&
                IPAddress.IsLoopback(remoteAddress));
        if (!result.IsSuccessful)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? "Impossible de créer le compte.");
            return View(model);
        }

        return RedirectToAction(nameof(Login));
    }

    [HttpPost, Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        logger.LogInformation("Déconnexion du compte client {UserId}.", userId);
        await HttpContext.SignOutAsync("HotelCookie");
        return RedirectToAction("Index", "Home");
    }

    [Authorize(Roles = "Client")]
    public IActionResult ChangePassword() => View(new ChangePasswordViewModel());

    [Authorize(Roles = "Client")]
    public async Task<IActionResult> Profile(CancellationToken token)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)) return Challenge();
        var profile = await clientProfiles.GetProfileAsync(userId, token);
        return profile is null ? NotFound() : View(new ClientProfileViewModel
        { Nom = profile.Nom, Prenom = profile.Prenom, Email = profile.Email, Telephone = profile.Telephone });
    }

    [HttpPost, Authorize(Roles = "Client"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(ClientProfileViewModel model, CancellationToken token)
    {
        if (!ModelState.IsValid) return View(model);
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)) return Challenge();
        var result = await clientProfiles.UpdateProfileAsync(userId, model.Nom, model.Prenom,
            model.Email, model.Telephone, token);
        if (!result.IsSuccessful)
        {
            ModelState.AddModelError(string.Empty, result.Message ?? "Mise à jour impossible.");
            return View(model);
        }
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId.ToString()),
            new(ClaimTypes.Name, $"{model.Prenom.Trim()} {model.Nom.Trim()}"),
            new(ClaimTypes.Email, model.Email.Trim().ToUpperInvariant()),
            new(ClaimTypes.Role, RoleUtilisateur.Client.ToString())
        };
        await HttpContext.SignInAsync("HotelCookie", new ClaimsPrincipal(
            new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)));
        TempData["AccountMessage"] = "Profil mis à jour.";
        return RedirectToAction(nameof(Profile));
    }

    [HttpPost, Authorize(Roles = "Client"), ValidateAntiForgeryToken, EnableRateLimiting("account")]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model, CancellationToken token)
    {
        if (!ModelState.IsValid) return View(model);
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)) return Challenge();
        var result = await authenticationService.ChangePasswordAsync(userId,
            model.CurrentPassword, model.NewPassword, token);
        if (!result.IsSuccessful)
        {
            ModelState.AddModelError(string.Empty, "Mot de passe actuel incorrect ou nouveau mot de passe invalide.");
            return View(model);
        }
        TempData["AccountMessage"] = "Mot de passe modifié.";
        return RedirectToAction(nameof(ChangePassword));
    }

    [AllowAnonymous]
    public IActionResult AccessDenied() => View();
}
