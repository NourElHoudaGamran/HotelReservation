using System.Windows.Controls;

namespace Hotel.Admin;

internal sealed class PagedGridState<T>(int pageSize = 10)
{
    private IReadOnlyList<T> _items = [];
    private int _page;

    public void SetItems(DataGrid grid, IEnumerable<T> items)
    {
        _items = items.ToList();
        _page = 0;
        Show(grid);
    }

    public string PageLabel => $"Page {_page + 1} / {Math.Max(1, (int)Math.Ceiling(_items.Count / (double)pageSize))}";

    public void Previous(DataGrid grid) { if (_page > 0) _page--; Show(grid); }
    public void Next(DataGrid grid) { if ((_page + 1) * pageSize < _items.Count) _page++; Show(grid); }

    private void Show(DataGrid grid) => grid.ItemsSource = _items.Skip(_page * pageSize).Take(pageSize).ToList();
}
