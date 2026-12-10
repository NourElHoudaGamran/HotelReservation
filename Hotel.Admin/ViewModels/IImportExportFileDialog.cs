namespace Hotel.Admin.ViewModels;

public interface IImportExportFileDialog
{
    string? ChooseExportPath(string fileName, bool excel);
    string? ChooseImportPath();
}
