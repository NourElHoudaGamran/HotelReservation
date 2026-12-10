using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using Hotel.Data.Models.Enums;
using Hotel.Data.Services;
using Microsoft.Extensions.Logging;

namespace Hotel.Admin.ViewModels;

public sealed record RoomTypeFilterOption(int? Id, string Label);
public sealed record RoomStateOption(EtatChambre? Value, string Label);
public sealed record CatalogSortOption(string Value, string Label);
public interface ICatalogManagementInteraction
{
    bool ConfirmTypeDeletion(string typeName);
    bool ConfirmRoomRemoval(string roomNumber);
}

public sealed class CatalogViewModel : INotifyPropertyChanged
{
    private const int PageSize = 10;
    private readonly CatalogManagementService _catalog;
    private readonly IImageFilePicker _imageFilePicker;
    private readonly ICatalogManagementInteraction _interaction;
    private readonly ILogger<CatalogViewModel> _logger;
    private readonly AsyncRequestQueue _loadQueue;
    private int _typePage = 1;
    private int _typePageCount = 1;
    private int _roomPage = 1;
    private int _roomPageCount = 1;
    private string _typeSearchText = string.Empty;
    private string _roomSearchText = string.Empty;
    private string _floorFilterText = string.Empty;
    private int? _selectedRoomTypeFilterId;
    private EtatChambre? _selectedRoomStateFilter;
    private string _typeSortBy = "name";
    private string _roomSortBy = "number";
    private RoomTypeSummary? _selectedType;
    private RoomImageSummary? _selectedImage;
    private RoomSummary? _selectedRoom;
    private string _typeName = string.Empty;
    private string _typeDescription = string.Empty;
    private string _capacityText = string.Empty;
    private string _priceText = string.Empty;
    private string _typeStatus = string.Empty;
    private string _roomNumber = string.Empty;
    private string _roomFloorText = string.Empty;
    private int? _selectedRoomTypeId;
    private EtatChambre _selectedRoomState = EtatChambre.EnService;
    private string _roomStatus = string.Empty;
    private string _typesPageLabel = "Page 1 / 1";
    private string _roomsPageLabel = "Page 1 / 1";

    public CatalogViewModel(CatalogManagementService catalog, IImageFilePicker imageFilePicker,
        ICatalogManagementInteraction interaction, ILogger<CatalogViewModel> logger, AsyncRequestQueue loadQueue)
    {
        _catalog = catalog;
        _imageFilePicker = imageFilePicker;
        _interaction = interaction;
        _logger = logger;
        _loadQueue = loadQueue;
        SearchTypesCommand = new AsyncRelayCommand(() => LoadTypesAsync());
        CreateTypeCommand = new AsyncRelayCommand(CreateTypeAsync);
        UpdateTypeCommand = new AsyncRelayCommand(UpdateTypeAsync);
        DeleteTypeCommand = new AsyncRelayCommand(DeleteTypeAsync);
        AddImageCommand = new AsyncRelayCommand(AddImageAsync);
        SetMainImageCommand = new AsyncRelayCommand(SetMainImageAsync);
        PreviousTypesCommand = new AsyncRelayCommand(() => LoadTypesAsync(_typePage - 1), () => _typePage > 1);
        NextTypesCommand = new AsyncRelayCommand(() => LoadTypesAsync(_typePage + 1), () => _typePage < _typePageCount);
        SearchRoomsCommand = new AsyncRelayCommand(() => LoadRoomsAsync());
        CreateRoomCommand = new AsyncRelayCommand(() => SaveRoomAsync(null));
        UpdateRoomCommand = new AsyncRelayCommand(UpdateRoomAsync);
        DeleteRoomCommand = new AsyncRelayCommand(DeleteRoomAsync);
        PreviousRoomsCommand = new AsyncRelayCommand(() => LoadRoomsAsync(_roomPage - 1), () => _roomPage > 1);
        NextRoomsCommand = new AsyncRelayCommand(() => LoadRoomsAsync(_roomPage + 1), () => _roomPage < _roomPageCount);
        TypeSortCommand = new AsyncRelayCommand<DataGridSortRequest>(SortTypesAsync);
        RoomSortCommand = new AsyncRelayCommand<DataGridSortRequest>(SortRoomsAsync);
    }

    public ObservableCollection<RoomTypeSummary> Types { get; } = [];
    public ObservableCollection<RoomTypeSummary> AllRoomTypes { get; } = [];
    public ObservableCollection<RoomTypeFilterOption> RoomTypeFilters { get; } = [];
    public ObservableCollection<RoomStateOption> RoomStateFilters { get; } = [];
    public ObservableCollection<RoomStateOption> RoomStateOptions { get; } = [];
    public ObservableCollection<RoomImageSummary> Images { get; } = [];
    public ObservableCollection<RoomSummary> Rooms { get; } = [];
    public IReadOnlyList<CatalogSortOption> TypeSortOptions { get; } =
    [
        new("name", "Nom"),
        new("price", "Tarif croissant"),
        new("price_desc", "Tarif décroissant"),
        new("capacity", "Capacité décroissante")
    ];
    public IReadOnlyList<CatalogSortOption> RoomSortOptions { get; } =
    [
        new("number", "Numéro"),
        new("floor", "Étage"),
        new("type", "Type"),
        new("state", "État")
    ];

    public AsyncRelayCommand SearchTypesCommand { get; }
    public AsyncRelayCommand CreateTypeCommand { get; }
    public AsyncRelayCommand UpdateTypeCommand { get; }
    public AsyncRelayCommand DeleteTypeCommand { get; }
    public AsyncRelayCommand AddImageCommand { get; }
    public AsyncRelayCommand SetMainImageCommand { get; }
    public AsyncRelayCommand PreviousTypesCommand { get; }
    public AsyncRelayCommand NextTypesCommand { get; }
    public AsyncRelayCommand SearchRoomsCommand { get; }
    public AsyncRelayCommand CreateRoomCommand { get; }
    public AsyncRelayCommand UpdateRoomCommand { get; }
    public AsyncRelayCommand DeleteRoomCommand { get; }
    public AsyncRelayCommand PreviousRoomsCommand { get; }
    public AsyncRelayCommand NextRoomsCommand { get; }
    public AsyncRelayCommand<DataGridSortRequest> TypeSortCommand { get; }
    public AsyncRelayCommand<DataGridSortRequest> RoomSortCommand { get; }

    public string TypeSearchText { get => _typeSearchText; set => Set(ref _typeSearchText, value); }
    public string RoomSearchText { get => _roomSearchText; set => Set(ref _roomSearchText, value); }
    public string FloorFilterText { get => _floorFilterText; set => Set(ref _floorFilterText, value); }
    public int? SelectedRoomTypeFilterId { get => _selectedRoomTypeFilterId; set => Set(ref _selectedRoomTypeFilterId, value); }
    public EtatChambre? SelectedRoomStateFilter { get => _selectedRoomStateFilter; set => Set(ref _selectedRoomStateFilter, value); }
    public string TypeSortBy { get => _typeSortBy; set => Set(ref _typeSortBy, value); }
    public string RoomSortBy { get => _roomSortBy; set => Set(ref _roomSortBy, value); }
    public string TypeName { get => _typeName; set => Set(ref _typeName, value); }
    public string TypeDescription { get => _typeDescription; set => Set(ref _typeDescription, value); }
    public string CapacityText { get => _capacityText; set => Set(ref _capacityText, value); }
    public string PriceText { get => _priceText; set => Set(ref _priceText, value); }
    public string TypeStatus { get => _typeStatus; private set => Set(ref _typeStatus, value); }
    public string RoomNumber { get => _roomNumber; set => Set(ref _roomNumber, value); }
    public string RoomFloorText { get => _roomFloorText; set => Set(ref _roomFloorText, value); }
    public int? SelectedRoomTypeId { get => _selectedRoomTypeId; set => Set(ref _selectedRoomTypeId, value); }
    public EtatChambre SelectedRoomState { get => _selectedRoomState; set => Set(ref _selectedRoomState, value); }
    public string RoomStatus { get => _roomStatus; private set => Set(ref _roomStatus, value); }
    public string TypesPageLabel { get => _typesPageLabel; private set => Set(ref _typesPageLabel, value); }
    public string RoomsPageLabel { get => _roomsPageLabel; private set => Set(ref _roomsPageLabel, value); }

    public RoomTypeSummary? SelectedType
    {
        get => _selectedType;
        set
        {
            if (!Set(ref _selectedType, value)) return;
            SelectedImage = null;
            Images.Clear();
            if (value is null)
            {
                TypeName = TypeDescription = CapacityText = PriceText = string.Empty;
                return;
            }
            TypeName = value.Nom;
            TypeDescription = value.Description ?? string.Empty;
            CapacityText = value.Capacite.ToString(CultureInfo.CurrentCulture);
            PriceText = value.TarifParNuit.ToString(CultureInfo.CurrentCulture);
            _ = LoadImagesAsync(value.Id);
        }
    }

    public RoomImageSummary? SelectedImage { get => _selectedImage; set => Set(ref _selectedImage, value); }

    public RoomSummary? SelectedRoom
    {
        get => _selectedRoom;
        set
        {
            if (!Set(ref _selectedRoom, value)) return;
            if (value is null)
            {
                RoomNumber = RoomFloorText = string.Empty;
                SelectedRoomTypeId = null;
                SelectedRoomState = EtatChambre.EnService;
                return;
            }
            RoomNumber = value.Numero;
            RoomFloorText = value.Etage.ToString(CultureInfo.CurrentCulture);
            SelectedRoomTypeId = value.TypeId;
            SelectedRoomState = value.Etat;
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public async Task InitializeAsync()
    {
        RoomStateFilters.Add(new(null, "Tous les états"));
        RoomStateFilters.Add(new(EtatChambre.EnService, "En service"));
        RoomStateFilters.Add(new(EtatChambre.EnMaintenance, "En maintenance"));
        RoomStateOptions.Add(new(EtatChambre.EnService, "En service"));
        RoomStateOptions.Add(new(EtatChambre.EnMaintenance, "En maintenance"));
        await LoadTypesAsync();
        await LoadRoomsAsync();
    }

    private async Task SortTypesAsync(DataGridSortRequest request)
    {
        var previousSort = TypeSortBy;
        TypeSortBy = request.SortMemberPath + (request.IsDescending ? "_desc" : string.Empty);
        var succeeded = await LoadTypesAsync(1);
        if (!succeeded) TypeSortBy = previousSort;
        request.Complete(succeeded);
    }

    private Task<bool> LoadTypesAsync(int requestedPage = 1, int? selectedId = null) => _loadQueue.EnqueueAsync(() => LoadTypesAsyncCoreAsync(requestedPage, selectedId));

    private async Task<bool> LoadTypesAsyncCoreAsync(int requestedPage, int? selectedId)
    {
        selectedId ??= SelectedType?.Id;
        try
        {
            var result = await _catalog.GetTypesPageAsync(TypeSearchText, requestedPage, PageSize,
                sort: TypeSortBy);
            var all = result.Items;
            _typePage = result.Page;
            _typePageCount = result.PageCount;
            AllRoomTypes.Clear();
            foreach (var type in await _catalog.GetTypesAsync()) AllRoomTypes.Add(type);
            RoomTypeFilters.Clear();
            RoomTypeFilters.Add(new(null, "Tous les types"));
            foreach (var type in AllRoomTypes) RoomTypeFilters.Add(new(type.Id, type.Nom));
            Types.Clear();
            foreach (var type in all) Types.Add(type);
            SelectedType = all.FirstOrDefault(type => type.Id == selectedId);
            TypesPageLabel = $"Page {_typePage} / {_typePageCount}";
            PreviousTypesCommand.NotifyCanExecuteChanged();
            NextTypesCommand.NotifyCanExecuteChanged();
            TypeStatus = string.Empty;
            return true;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Impossible de charger les types de chambres.");
            TypeStatus = "Impossible de charger les types de chambres. Vérifie la connexion à la base.";
            return false;
        }
    }

    private Task LoadImagesAsync(int typeId) => _loadQueue.EnqueueAsync(() => LoadImagesAsyncCoreAsync(typeId));

    private async Task LoadImagesAsyncCoreAsync(int typeId)
    {
        try
        {
            var images = await _catalog.GetImagesAsync(typeId);
            if (SelectedType?.Id != typeId) return;
            Images.Clear();
            foreach (var image in images) Images.Add(image);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Impossible de charger les images du type de chambre {RoomTypeId}.", typeId);
            TypeStatus = "Impossible de charger les images du type sélectionné.";
        }
    }

    private async Task CreateTypeAsync()
    {
        if (!TryTypeInputs(out var capacity, out var price))
        {
            TypeStatus = "Capacité ou tarif invalide.";
            return;
        }
        try
        {
            var result = await _loadQueue.EnqueueAsync(() => _catalog.SaveTypeAsync(null, TypeName, TypeDescription, capacity, price));
            if (result.IsSuccessful) await LoadTypesAsync(1, result.Id);
            TypeStatus = result.Message ?? "Type créé.";
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Impossible de créer un type de chambre.");
            TypeStatus = "Impossible d’enregistrer le type. Vérifie la connexion à la base.";
        }
    }

    private async Task UpdateTypeAsync()
    {
        if (SelectedType is not RoomTypeSummary type || !TryTypeInputs(out var capacity, out var price))
        {
            TypeStatus = "Sélectionne un type et vérifie les valeurs.";
            return;
        }
        try
        {
            var result = await _loadQueue.EnqueueAsync(() => _catalog.SaveTypeAsync(type.Id, TypeName, TypeDescription, capacity, price));
            if (result.IsSuccessful) await LoadTypesAsync(_typePage, type.Id);
            TypeStatus = result.Message ?? "Type modifié.";
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Impossible de modifier le type de chambre {RoomTypeId}.", type.Id);
            TypeStatus = "Impossible de modifier le type. Vérifie la connexion à la base.";
        }
    }

    private async Task DeleteTypeAsync()
    {
        if (SelectedType is not RoomTypeSummary type)
        {
            TypeStatus = "Sélectionne un type à supprimer.";
            return;
        }
        if (!_interaction.ConfirmTypeDeletion(type.Nom)) return;
        try
        {
            var result = await _loadQueue.EnqueueAsync(() => _catalog.DeleteTypeAsync(type.Id));
            if (result.IsSuccessful) await LoadTypesAsync(_typePage, null);
            TypeStatus = result.Message ?? (result.IsSuccessful ? "Type supprimé." : "Suppression impossible.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Impossible de supprimer le type de chambre {RoomTypeId}.", type.Id);
            TypeStatus = "Impossible de supprimer le type. Vérifie la connexion à la base.";
        }
    }

    private async Task AddImageAsync()
    {
        if (SelectedType is not RoomTypeSummary type)
        {
            TypeStatus = "Sélectionne un type.";
            return;
        }
        try
        {
            var path = _imageFilePicker.PickImageFile();
            if (string.IsNullOrWhiteSpace(path)) return;
            var content = await File.ReadAllBytesAsync(path);
            var result = await _loadQueue.EnqueueAsync(() => _catalog.AddImageAsync(type.Id, path, content, type.NombreImages == 0));
            TypeStatus = result.Message ?? "Image ajoutée dans la base.";
            if (result.IsSuccessful)
            {
                await LoadTypesAsync(_typePage, type.Id);
                await LoadImagesAsync(type.Id);
            }
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Impossible de lire ou d’enregistrer une image pour le type de chambre {RoomTypeId}.", type.Id);
            TypeStatus = "Impossible de lire ou d’enregistrer cette image.";
        }
    }

    private async Task SetMainImageAsync()
    {
        if (SelectedType is not RoomTypeSummary type || SelectedImage is not RoomImageSummary image)
        {
            TypeStatus = "Sélectionne un type et une image.";
            return;
        }
        try
        {
            var result = await _loadQueue.EnqueueAsync(() => _catalog.SetMainImageAsync(type.Id, image.Id));
            TypeStatus = result.Message ?? "Image principale mise à jour.";
            if (result.IsSuccessful)
            {
                await LoadTypesAsync(_typePage, type.Id);
                await LoadImagesAsync(type.Id);
            }
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Impossible de définir l’image {ImageId} comme principale pour le type {RoomTypeId}.",
                image.Id, type.Id);
            TypeStatus = "Impossible de définir l’image principale.";
        }
    }

    private async Task SortRoomsAsync(DataGridSortRequest request)
    {
        var previousSort = RoomSortBy;
        RoomSortBy = request.SortMemberPath + (request.IsDescending ? "_desc" : string.Empty);
        var succeeded = await LoadRoomsAsync(1);
        if (!succeeded) RoomSortBy = previousSort;
        request.Complete(succeeded);
    }

    private Task<bool> LoadRoomsAsync(int requestedPage = 1) => _loadQueue.EnqueueAsync(() => LoadRoomsAsyncCoreAsync(requestedPage));

    private async Task<bool> LoadRoomsAsyncCoreAsync(int requestedPage)
    {
        int? floor = null;
        if (!string.IsNullOrWhiteSpace(FloorFilterText))
        {
            if (!int.TryParse(FloorFilterText, out var parsedFloor))
            {
                RoomStatus = "L’étage du filtre doit être un nombre entier.";
                return false;
            }
            floor = parsedFloor;
        }
        try
        {
            var result = await _catalog.GetRoomsPageAsync(RoomSearchText, floor, SelectedRoomStateFilter,
                SelectedRoomTypeFilterId, requestedPage, PageSize, sort: RoomSortBy);
            _roomPage = result.Page;
            _roomPageCount = result.PageCount;
            SelectedRoom = null;
            Rooms.Clear();
            foreach (var room in result.Items) Rooms.Add(room);
            RoomsPageLabel = $"Page {_roomPage} / {_roomPageCount}";
            PreviousRoomsCommand.NotifyCanExecuteChanged();
            NextRoomsCommand.NotifyCanExecuteChanged();
            RoomStatus = string.Empty;
            return true;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Impossible de charger les chambres.");
            RoomStatus = "Impossible de charger les chambres. Vérifie la connexion à la base.";
            return false;
        }
    }

    private async Task SaveRoomAsync(int? roomId)
    {
        if (!int.TryParse(RoomFloorText, out var floor) || SelectedRoomTypeId is not int typeId)
        {
            RoomStatus = "Étage ou type de chambre invalide.";
            return;
        }
        try
        {
            var result = await _loadQueue.EnqueueAsync(() => _catalog.SaveRoomAsync(roomId, RoomNumber, floor, SelectedRoomState, typeId));
            if (result.IsSuccessful) await LoadRoomsAsync();
            RoomStatus = result.Message ?? "Chambre enregistrée.";
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Impossible d’enregistrer la chambre {RoomId}.", roomId);
            RoomStatus = "Impossible d’enregistrer la chambre. Vérifie la connexion à la base.";
        }
    }

    private Task UpdateRoomAsync()
    {
        if (SelectedRoom is not RoomSummary room)
        {
            RoomStatus = "Sélectionne une chambre à modifier.";
            return Task.CompletedTask;
        }
        return SaveRoomAsync(room.Id);
    }

    private async Task DeleteRoomAsync()
    {
        if (SelectedRoom is not RoomSummary room)
        {
            RoomStatus = "Sélectionne une chambre à supprimer.";
            return;
        }
        if (!_interaction.ConfirmRoomRemoval(room.Numero)) return;
        try
        {
            var result = await _loadQueue.EnqueueAsync(() => _catalog.DeleteRoomAsync(room.Id));
            if (result.IsSuccessful) await LoadRoomsAsync(_roomPage);
            RoomStatus = result.Message ?? (result.IsSuccessful ? "Chambre supprimée." : "Suppression impossible.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Impossible de supprimer la chambre {RoomId}.", room.Id);
            RoomStatus = "Impossible de supprimer la chambre. Vérifie la connexion à la base.";
        }
    }

    private bool TryTypeInputs(out int capacity, out decimal price)
    {
        var validCapacity = int.TryParse(CapacityText, out capacity);
        var validPrice = decimal.TryParse(PriceText, NumberStyles.Number, CultureInfo.CurrentCulture, out price);
        return validCapacity && validPrice;
    }

    private bool Set<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        return true;
    }
}




