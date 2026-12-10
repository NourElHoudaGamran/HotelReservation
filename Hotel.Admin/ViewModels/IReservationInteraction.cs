namespace Hotel.Admin.ViewModels;

public interface IReservationInteraction
{
    bool ConfirmCancellation();
    string? ChoosePdfPath(string fileName);
}
