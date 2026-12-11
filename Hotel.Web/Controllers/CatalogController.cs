using System.Security.Claims;
using Hotel.Data.Services;
using Hotel.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hotel.Web.Controllers;

public class CatalogController(ReservationManagementService reservations,
    ReservationDocumentService documents, SmtpEmailSender emailSender) : Controller
{
    [AllowAnonymous]
    public async Task<IActionResult> Index(CatalogSearchViewModel model, CancellationToken token)
    {
        if (model.Arrivee.HasValue != model.Depart.HasValue)
            ModelState.AddModelError(string.Empty, "Renseigne les deux dates pour rechercher une disponibilité.");
        if (model.Arrivee.HasValue && model.Depart.HasValue)
        {
            if (model.Arrivee.Value < DateOnly.FromDateTime(DateTime.Today))
                ModelState.AddModelError(nameof(model.Arrivee), "La date d’arrivée ne peut pas être passée.");
            if (model.Depart.Value <= model.Arrivee.Value)
                ModelState.AddModelError(nameof(model.Depart), "La date de départ doit être après la date d’arrivée.");
        }

        if (!ModelState.IsValid)
            model.Types = new PagedResult<AvailableRoomType>([], 0, 1, 9);
        else if (model.Arrivee.HasValue && model.Depart.HasValue)
            model.Types = await reservations.FindAvailableTypesPageAsync(model.Arrivee.Value, model.Depart.Value,
                model.Personnes, model.Page, 9, model.Sort, token);
        else
            model.Types = await reservations.GetPublicTypesAsync(model.Page, 9, model.Sort, token);
        return View(model);
    }

    [AllowAnonymous]
    public async Task<IActionResult> Details(int id, CancellationToken token)
    {
        var model = await reservations.GetPublicTypeDetailsAsync(id, token);
        return model is null ? NotFound() : View(model);
    }

    [Authorize(Roles = "Client")]
    public async Task<IActionResult> Book(int typeId, DateOnly arrivee, DateOnly depart, int personnes = 1,
        CancellationToken token = default)
    {
        var model = new CreateReservationViewModel
        { TypeChambreId = typeId, Arrivee = arrivee, Depart = depart, Personnes = personnes };
        await LoadQuoteAsync(model, token);
        return View(model);
    }

    [HttpPost, Authorize(Roles = "Client"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Book(CreateReservationViewModel model, CancellationToken token)
    {
        if (!ModelState.IsValid)
        {
            await LoadQuoteAsync(model, token);
            return View(model);
        }
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)) return Challenge();
        var clientId = await reservations.FindClientIdAsync(userId, token);
        if (clientId is null) return Forbid();
        var result = await reservations.CreateAsync(clientId.Value, userId, model.TypeChambreId,
            model.Arrivee, model.Depart, model.Personnes, token);
        if (!result.IsSuccessful)
        {
            ModelState.AddModelError(string.Empty, result.Message ?? "La réservation n’a pas pu être créée.");
            await LoadQuoteAsync(model, token);
            return View(model);
        }
        var bookingMessage = string.Empty;
        try
        {
            var pdf = await documents.GeneratePdfAsync(result.Code!, token);
            if (pdf is null)
            {
                bookingMessage = "La réservation est confirmée, mais le bon PDF n’a pas pu être généré. Contactez l’hôtel si nécessaire.";
            }
            else
            {
                var email = User.FindFirstValue(ClaimTypes.Email);
                if (string.IsNullOrWhiteSpace(email) ||
                    !await emailSender.SendReservationConfirmationAsync(email, result.Code!, pdf, token))
                    bookingMessage = "La réservation est confirmée et le bon PDF est disponible dans Mes réservations, mais l’email de confirmation n’a pas été envoyé.";
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            throw;
        }
        catch
        {
            bookingMessage = "La réservation est confirmée, mais le bon PDF ou l’email de confirmation a rencontré une erreur. Consultez Mes réservations ou contactez l’hôtel.";
        }
        TempData["ReservationCode"] = result.Code;
        if (!string.IsNullOrWhiteSpace(bookingMessage)) TempData["ReservationMessage"] = bookingMessage;
        return RedirectToAction(nameof(MyReservations));
    }

    private async Task LoadQuoteAsync(CreateReservationViewModel model, CancellationToken token) =>
        model.Quote = await reservations.GetQuoteAsync(model.TypeChambreId, model.Arrivee,
            model.Depart, model.Personnes, token);

    [Authorize(Roles = "Client")]
    public async Task<IActionResult> DownloadPdf(int id, CancellationToken token)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)) return Challenge();
        var pdf = await documents.GenerateCustomerPdfAsync(id, userId, token);
        return pdf is null ? NotFound() : File(pdf.Content, "application/pdf", $"Reservation-{pdf.Code}.pdf");
    }

    [Authorize(Roles = "Client")]
    public async Task<IActionResult> MyReservations(MyReservationsViewModel model, CancellationToken token)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)) return Challenge();
        model.Reservations = await reservations.GetCustomerReservationsPageAsync(userId, model.Page, 10,
            model.Search, model.Status, model.Sort, token);
        return View(model);
    }

    [HttpPost, Authorize(Roles = "Client"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id, CancellationToken token)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)) return Challenge();
        var result = await reservations.CancelClientReservationAsync(id, userId, DateOnly.FromDateTime(DateTime.Today), token);
        var message = result.IsSuccessful ? "Réservation annulée." : result.Message;
        if (result.IsSuccessful)
        {
            var email = User.FindFirstValue(ClaimTypes.Email);
            if (result.Code is not null && !string.IsNullOrWhiteSpace(email))
            {
                try
                {
                    if (!await emailSender.SendReservationCancellationAsync(email, result.Code, token))
                        message += " L’email de notification n’a pas pu être envoyé.";
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested)
                {
                    throw;
                }
                catch
                {
                    message += " L’email de notification a échoué.";
                }
            }
        }
        TempData["ReservationMessage"] = message;
        return RedirectToAction(nameof(MyReservations));
    }
}
