using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Hotel.Admin.ViewModels;

namespace Hotel.Admin.Behaviors;

public static class ServerSideSortBehavior
{
    public static readonly DependencyProperty CommandProperty = DependencyProperty.RegisterAttached(
        "Command", typeof(ICommand), typeof(ServerSideSortBehavior), new PropertyMetadata(null, OnCommandChanged));
    public static readonly DependencyProperty DefaultSortMemberPathProperty = DependencyProperty.RegisterAttached(
        "DefaultSortMemberPath", typeof(string), typeof(ServerSideSortBehavior), new PropertyMetadata(null, OnDefaultSortChanged));
    public static readonly DependencyProperty DefaultSortDescendingProperty = DependencyProperty.RegisterAttached(
        "DefaultSortDescending", typeof(bool), typeof(ServerSideSortBehavior), new PropertyMetadata(false, OnDefaultSortChanged));

    public static void SetCommand(DependencyObject element, ICommand? value) => element.SetValue(CommandProperty, value);
    public static ICommand? GetCommand(DependencyObject element) => (ICommand?)element.GetValue(CommandProperty);
    public static void SetDefaultSortMemberPath(DependencyObject element, string? value) => element.SetValue(DefaultSortMemberPathProperty, value);
    public static string? GetDefaultSortMemberPath(DependencyObject element) => (string?)element.GetValue(DefaultSortMemberPathProperty);
    public static void SetDefaultSortDescending(DependencyObject element, bool value) => element.SetValue(DefaultSortDescendingProperty, value);
    public static bool GetDefaultSortDescending(DependencyObject element) => (bool)element.GetValue(DefaultSortDescendingProperty);

    private static void OnCommandChanged(DependencyObject element, DependencyPropertyChangedEventArgs args)
    {
        if (element is not DataGrid grid) return;
        grid.Sorting -= OnSorting;
        if (args.NewValue is ICommand) grid.Sorting += OnSorting;
        grid.Loaded -= OnGridLoaded;
        grid.Loaded += OnGridLoaded;
        ApplyDefaultSort(grid);
    }

    private static void OnGridLoaded(object sender, RoutedEventArgs args)
    {
        if (sender is DataGrid grid) ApplyDefaultSort(grid);
    }

    private static void OnDefaultSortChanged(DependencyObject element, DependencyPropertyChangedEventArgs args)
    {
        if (element is DataGrid grid) ApplyDefaultSort(grid);
    }

    private static void ApplyDefaultSort(DataGrid grid)
    {
        var path = GetDefaultSortMemberPath(grid);
        foreach (var column in grid.Columns)
            column.SortDirection = column.SortMemberPath == path && !string.IsNullOrWhiteSpace(path)
                ? (GetDefaultSortDescending(grid) ? ListSortDirection.Descending : ListSortDirection.Ascending)
                : null;
    }

    private static void OnSorting(object sender, DataGridSortingEventArgs args)
    {
        if (sender is not DataGrid grid || string.IsNullOrWhiteSpace(args.Column.SortMemberPath)) return;
        var command = GetCommand(grid);
        if (command is null) return;

        var direction = args.Column.SortDirection == ListSortDirection.Ascending
            ? ListSortDirection.Descending : ListSortDirection.Ascending;
        var previousIndicators = grid.Columns
            .Where(column => column.SortDirection.HasValue)
            .Select(column => (Column: column, Direction: column.SortDirection!.Value))
            .ToArray();
        var request = new DataGridSortRequest(args.Column.SortMemberPath,
            direction == ListSortDirection.Descending, succeeded =>
            {
                if (succeeded) return;
                foreach (var column in grid.Columns) column.SortDirection = null;
                foreach (var previous in previousIndicators) previous.Column.SortDirection = previous.Direction;
            });

        // A rejected click must not alter the indicator. The command disables itself while loading.
        if (!command.CanExecute(request))
        {
            args.Handled = true;
            return;
        }

        args.Handled = true;
        foreach (var column in grid.Columns) column.SortDirection = null;
        args.Column.SortDirection = direction;
        command.Execute(request);
    }
}
