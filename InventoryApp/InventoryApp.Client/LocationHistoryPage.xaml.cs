using System.Collections.ObjectModel;
using InventoryApp.Client.Models;
using InventoryApp.Client.Services;

namespace InventoryApp.Client;

public partial class LocationHistoryPage : ContentPage
{
    private readonly ApiService _api;
    private readonly int _assetId;
    private readonly ObservableCollection<LocationHistoryPeriodGroup> _groups = new();

    public LocationHistoryPage(ApiService api, int assetId, string assetName)
    {
        InitializeComponent();
        _api = api;
        _assetId = assetId;

        HeaderLabel.Text = assetName;
        HistoryList.ItemsSource = _groups;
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
            var periods = await _api.GetLocationHistoryAsync(_assetId);
            _groups.Clear();
            foreach (var period in periods)
                _groups.Add(new LocationHistoryPeriodGroup(period));
        }
        catch (Exception ex)
        {
            ErrorLabel.Text = $"Nem sikerült betölteni a helytörténetet: {ex.Message}";
            ErrorLabel.IsVisible = true;
        }
        finally
        {
            LoadingIndicator.IsRunning = false;
            LoadingIndicator.IsVisible = false;
        }
    }

    private async void OnCloseClicked(object sender, EventArgs e) => await Navigation.PopModalAsync();
}
