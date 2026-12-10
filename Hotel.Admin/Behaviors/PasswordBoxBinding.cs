using System.Windows;
using System.Windows.Controls;

namespace Hotel.Admin.Behaviors;

public static class PasswordBoxBinding
{
    public static readonly DependencyProperty IsEnabledProperty = DependencyProperty.RegisterAttached(
        "IsEnabled", typeof(bool), typeof(PasswordBoxBinding), new PropertyMetadata(false, OnIsEnabledChanged));

    public static readonly DependencyProperty BoundPasswordProperty = DependencyProperty.RegisterAttached(
        "BoundPassword", typeof(string), typeof(PasswordBoxBinding), new FrameworkPropertyMetadata(
            string.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnBoundPasswordChanged));

    private static readonly DependencyProperty IsUpdatingProperty = DependencyProperty.RegisterAttached(
        "IsUpdating", typeof(bool), typeof(PasswordBoxBinding), new PropertyMetadata(false));

    public static bool GetIsEnabled(DependencyObject element) => (bool)element.GetValue(IsEnabledProperty);
    public static void SetIsEnabled(DependencyObject element, bool value) => element.SetValue(IsEnabledProperty, value);
    public static string GetBoundPassword(DependencyObject element) => (string)element.GetValue(BoundPasswordProperty);
    public static void SetBoundPassword(DependencyObject element, string value) => element.SetValue(BoundPasswordProperty, value);

    private static void OnIsEnabledChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        if (sender is not PasswordBox box) return;
        if ((bool)args.NewValue) box.PasswordChanged += PasswordChanged;
        else box.PasswordChanged -= PasswordChanged;
    }

    private static void OnBoundPasswordChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        if (sender is not PasswordBox box || (bool)box.GetValue(IsUpdatingProperty)) return;
        var password = args.NewValue as string ?? string.Empty;
        if (box.Password == password) return;
        box.SetValue(IsUpdatingProperty, true);
        box.Password = password;
        box.SetValue(IsUpdatingProperty, false);
    }

    private static void PasswordChanged(object sender, RoutedEventArgs args)
    {
        if (sender is not PasswordBox box || (bool)box.GetValue(IsUpdatingProperty)) return;
        box.SetValue(IsUpdatingProperty, true);
        box.SetCurrentValue(BoundPasswordProperty, box.Password);
        box.SetValue(IsUpdatingProperty, false);
    }
}
