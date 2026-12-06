using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using InventoryApp.Client.Models;
using InventoryApp.Client.Services;

namespace InventoryApp.Client;

// Egy szerkeszthető kódsor a Kódok listában - csak a kliensen él,
// mentéskor AssetCodeItem-mé alakítjuk.
public class EditableAssetCode : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    public string CodeType { get; set; } = string.Empty;
    public string CodeValue { get; set; } = string.Empty;

    private bool _isPrimary;
    public bool IsPrimary
    {
        get => _isPrimary;
        set
        {
            if (_isPrimary == value) return;
            _isPrimary = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsPrimary)));
        }
    }
}

public partial class AssetEditPage : ContentPage
{
    private readonly ApiService _api;
    private readonly int? _assetId; // null = új eszköz felvétele

    private readonly ObservableCollection<EditableAssetCode> _codes = new();
    private List<AssetTypeItem> _types = new();
    private List<ZoneItem> _zones = new();
    private List<ResponsiblePersonItem> _responsiblePersons = new();

    public AssetEditPage(ApiService api, int? assetId)
    {
        InitializeComponent();
        _api = api;
        _assetId = assetId;

        Title = assetId is null ? "Új eszköz" : "Eszköz szerkesztése";
        SourceIdPanel.IsVisible = assetId is null;

        CodesList.ItemsSource = _codes;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        try
        {
            _types = await _api.GetAssetTypesAsync();
            _zones = await _api.GetZonesAsync(includeInactive: true);
            _responsiblePersons = await _api.GetResponsiblePersonsAsync();

            TypePicker.ItemsSource = _types.Select(t => t.Name).ToList();
            ZonePicker.ItemsSource = _zones.Select(z => z.Display).ToList();

            var responsibleNames = new List<string> { "— Nincs megadva —" };
            responsibleNames.AddRange(_responsiblePersons.Select(p => p.Name));
            ResponsiblePicker.ItemsSource = responsibleNames;

            if (_assetId is int id)
            {
                var detail = await _api.GetAssetDetailAsync(id);
                if (detail is null)
                {
                    ErrorLabel.Text = "Az eszköz nem található.";
                    ErrorLabel.IsVisible = true;
                    return;
                }
                Fill(detail);
            }
            else
            {
                // Új eszköz: induláskor egy üres, elsődleges kódsor
                _codes.Add(new EditableAssetCode { IsPrimary = true });
                ResponsiblePicker.SelectedIndex = 0;
            }
        }
        catch (Exception ex)
        {
            ErrorLabel.Text = $"Nem sikerült betölteni az adatokat: {ex.Message}";
            ErrorLabel.IsVisible = true;
        }
    }

    private void Fill(AssetDetail detail)
    {
        SourceIdLabel.Text = $"Egyedi azonosító: {detail.SourceId}";
        NameEntry.Text = detail.Name;

        var typeIndex = _types.FindIndex(t => t.Id == detail.AssetTypeId);
        TypePicker.SelectedIndex = typeIndex;

        var zoneIndex = _zones.FindIndex(z => z.Id == detail.InventoryZoneId);
        ZonePicker.SelectedIndex = zoneIndex;

        QuantityEntry.Text = detail.ExpectedQuantity.ToString();

        if (detail.ActivationDate is DateTime activation)
        {
            ActivationSwitch.IsToggled = true;
            ActivationDatePicker.IsVisible = true;
            ActivationDatePicker.Date = activation.ToLocalTime().Date;
        }

        PurchaseValueEntry.Text = detail.PurchaseValue?.ToString(CultureInfo.InvariantCulture);
        NetBookValueEntry.Text = detail.NetBookValue?.ToString(CultureInfo.InvariantCulture);

        var responsibleIndex = detail.ResponsiblePersonId is int rid
            ? _responsiblePersons.FindIndex(p => p.Id == rid)
            : -1;
        ResponsiblePicker.SelectedIndex = responsibleIndex + 1;

        _codes.Clear();
        foreach (var c in detail.Codes)
            _codes.Add(new EditableAssetCode { CodeType = c.CodeType, CodeValue = c.CodeValue, IsPrimary = c.IsPrimary });
    }

    // --- Kódok szerkesztése ---

    private void OnAddCodeClicked(object sender, EventArgs e)
    {
        _codes.Add(new EditableAssetCode { IsPrimary = _codes.Count == 0 });
    }

    private void OnRemoveCodeClicked(object sender, EventArgs e)
    {
        if ((sender as Button)?.BindingContext is not EditableAssetCode row) return;
        _codes.Remove(row);

        // Ha az eltávolított sor volt az elsődleges, és maradt még kód, jelöljük az elsőt
        if (row.IsPrimary && _codes.Count > 0 && !_codes.Any(c => c.IsPrimary))
            _codes[0].IsPrimary = true;
    }

    // Csak egy kód lehet elsődleges - amikor egyet bejelölnek, a többit kijelöljük
    private void OnPrimaryCheckedChanged(object sender, CheckedChangedEventArgs e)
    {
        if (!e.Value) return;
        if ((sender as CheckBox)?.BindingContext is not EditableAssetCode changed) return;

        foreach (var row in _codes.Where(r => r != changed))
            row.IsPrimary = false;
    }

    // --- Dátum ---

    private void OnActivationSwitchToggled(object sender, ToggledEventArgs e)
    {
        ActivationDatePicker.IsVisible = e.Value;
    }

    // --- Mentés ---

    private async void OnSaveClicked(object sender, EventArgs e)
    {
        ErrorLabel.IsVisible = false;

        var name = NameEntry.Text?.Trim() ?? "";
        if (name.Length == 0)
        {
            ShowError("A név nem lehet üres.");
            return;
        }

        if (TypePicker.SelectedIndex < 0)
        {
            ShowError("Válassz eszköztípust.");
            return;
        }

        if (ZonePicker.SelectedIndex < 0)
        {
            ShowError("Válassz leltárkörzetet.");
            return;
        }

        if (!int.TryParse(QuantityEntry.Text, out var quantity) || quantity < 1)
        {
            ShowError("Az elvárt mennyiség legalább 1 kell legyen.");
            return;
        }

        if (_codes.Count == 0 || _codes.Any(c => string.IsNullOrWhiteSpace(c.CodeType) || string.IsNullOrWhiteSpace(c.CodeValue)))
        {
            ShowError("Legalább egy, teljesen kitöltött kódot meg kell adni.");
            return;
        }

        if (_codes.Count(c => c.IsPrimary) != 1)
        {
            ShowError("Pontosan egy elsődleges kódot jelölj meg.");
            return;
        }

        var newResponsibleName = NewResponsibleEntry.Text?.Trim();

        try
        {
            int? responsiblePersonId;

            if (!string.IsNullOrWhiteSpace(newResponsibleName))
            {
                var (created, error) = await _api.CreateResponsiblePersonAsync(newResponsibleName);
                if (created is null)
                {
                    ShowError(error ?? "Nem sikerült létrehozni az új felelőst.");
                    return;
                }
                responsiblePersonId = created.Id;
            }
            else if (ResponsiblePicker.SelectedIndex > 0)
            {
                responsiblePersonId = _responsiblePersons[ResponsiblePicker.SelectedIndex - 1].Id;
            }
            else
            {
                responsiblePersonId = null;
            }

            var payload = new AssetUpsertPayload
            {
                Name = name,
                SourceId = _assetId is null ? SourceIdEntry.Text?.Trim() : null,
                AssetTypeId = _types[TypePicker.SelectedIndex].Id,
                InventoryZoneId = _zones[ZonePicker.SelectedIndex].Id,
                ExpectedQuantity = quantity,
                ActivationDate = ActivationSwitch.IsToggled
                    ? ActivationDatePicker.Date
                    : null,
                PurchaseValue = ParseDecimalOrNull(PurchaseValueEntry.Text),
                NetBookValue = ParseDecimalOrNull(NetBookValueEntry.Text),
                ResponsiblePersonId = responsiblePersonId,
                Codes = _codes.Select(c => new AssetCodeItem
                {
                    CodeType = c.CodeType.Trim(),
                    CodeValue = c.CodeValue.Trim(),
                    IsPrimary = c.IsPrimary
                }).ToList()
            };

            var (result, saveError) = _assetId is int id
                ? await _api.UpdateAssetAsync(id, payload)
                : await _api.CreateAssetAsync(payload);

            if (result is null)
            {
                ShowError(saveError ?? "Nem sikerült menteni.");
                return;
            }

            await Navigation.PopModalAsync();
        }
        catch (Exception ex)
        {
            ShowError($"Nem sikerült menteni: {ex.Message}");
        }
    }

    private static decimal? ParseDecimalOrNull(string? text) =>
        string.IsNullOrWhiteSpace(text) ? null
        : decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out var value) ? value
        : decimal.TryParse(text, NumberStyles.Number, CultureInfo.CurrentCulture, out var value2) ? value2
        : null;

    private void ShowError(string message)
    {
        ErrorLabel.Text = message;
        ErrorLabel.IsVisible = true;
    }

    private async void OnCancelClicked(object sender, EventArgs e) => await Navigation.PopModalAsync();
}
