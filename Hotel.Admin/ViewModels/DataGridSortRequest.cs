namespace Hotel.Admin.ViewModels;

public sealed record DataGridSortRequest(string SortMemberPath, bool IsDescending, Action<bool> Complete);
