using Hotel.Admin.ViewModels;
using Microsoft.Win32;

namespace Hotel.Admin.Behaviors;

public sealed class WpfImageFilePicker : IImageFilePicker
{
    public string? PickImageFile()
    {
        var dialog = new OpenFileDialog { Filter = "Images|*.png;*.jpg;*.jpeg;*.webp;*.bmp" };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }
}
