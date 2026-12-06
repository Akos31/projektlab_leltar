using System.Collections.ObjectModel;
using InventoryApp.Client.Models;
using InventoryApp.Client.Services;

namespace InventoryApp.Client;

public partial class AccessoryCheckPage : ContentPage
{
    private readonly ApiService _api;
    private readonly int _assetId;
    private readonly int _periodId;
    private readonly ObservableCollection<AccessoryItem> _accessories = new();

    public AccessoryCheckPage(ApiService api, int assetId, string assetName, int periodId)
    {
        InitializeComponent();
        _api = api;
        _assetId = assetId;
        _periodId = periodId;

        HeaderLabel.Text = assetName;
        AccessoryList.ItemsSource = _accessories;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        LoadingIndicator.IsRunning = true;
        LoadingIndicator.IsVisible = true;
        try
        {
            var items = await _api.GetAccessoriesAsync(_assetId, _periodId);
            _accessories.Clear();
            foreach (var item in items)
                _accessories.Add(item);
        }
        catch (Exception ex)
        {
            ErrorLabel.Text = $"Nem sikerült betölteni: {ex.Message}";
            ErrorLabel.IsVisible = true;
        }
        finally
        {
            LoadingIndicator.IsRunning = false;
            LoadingIndicator.IsVisible = false;
        }
    }

    private async void OnVerifiedClicked(object sender, EventArgs e) => await SetStatusAsync(sender, "verified");

    private async void OnMissingClicked(object sender, EventArgs e) => await SetStatusAsync(sender, "missing");

    private async Task SetStatusAsync(object sender, string status)
    {
        if ((sender as Button)?.BindingContext is not AccessoryItem item)
            return;

        ErrorLabel.IsVisible = false;
        try
        {
            var (ok, error) = await _api.CheckAccessoryAsync(_assetId, item.Id, _periodId, status);
            if (!ok)
            {
                ErrorLabel.Text = error ?? "Nem sikerült menteni.";
                ErrorLabel.IsVisible = true;
                return;
            }

            await LoadAsync();
        }
        catch (Exception ex)
        {
            ErrorLabel.Text = $"Nem sikerült menteni: {ex.Message}";
            ErrorLabel.IsVisible = true;
        }
    }

    private async void OnCloseClicked(object sender, EventArgs e) => await Navigation.PopModalAsync();
}
