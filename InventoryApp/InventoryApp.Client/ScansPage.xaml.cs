using System.Collections.ObjectModel;
using InventoryApp.Client.Models;
using InventoryApp.Client.Services;

namespace InventoryApp.Client
{
    public partial class ScansPage : ContentPage
    {
        private readonly ApiService _api;
        private readonly RealtimeService _realtime;
        private readonly UserSession _session;
        private readonly ObservableCollection<ScanItem> _scans = new();
        private bool _loading;

        public ScansPage(ApiService api, RealtimeService realtime, UserSession session)
        {
            InitializeComponent();
            _api = api;
            _realtime = realtime;
            _session = session;
            ScanList.ItemsSource = _scans;

            _realtime.ScanCreated += async (_, _) => await ReloadAsync();
            _realtime.ScanVoided += async (_, _) => await ReloadAsync();
            _realtime.PeriodChanged += async (_, _) => await ReloadAsync();
            _realtime.StatusChanged += (_, _) => UpdateLiveLabel();
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            UpdateLiveLabel();
            await LoadZonesAsync();
            await LoadPeriodsAsync();
            await RefreshAsync();
        }

        private async Task LoadZonesAsync()
        {
            _loading = true;
            try
            {
                int keep = (ZoneFilter.SelectedItem as ZoneItem)?.Id ?? 0;
                var zones = await _api.GetZonesAsync(true);
                zones.Insert(0, new ZoneItem { Id = 0, Code = "Összes körzet" });
                ZoneFilter.ItemsSource = zones;
                ZoneFilter.SelectedItem = zones.FirstOrDefault(z => z.Id == keep);
            }
            catch (Exception ex)
            {
                CountLabel.Text = $"A szerver nem érhető el: {ex.Message}";
            }
            finally { _loading = false; }
        }

        // Időszakok csak konkrét körzetnél választhatók
        private async Task LoadPeriodsAsync()
        {
            _loading = true;
            try
            {
                var zone = ZoneFilter.SelectedItem as ZoneItem;
                if (zone == null || zone.Id == 0)
                {
                    PeriodFilter.ItemsSource = null;
                    PeriodFilter.IsEnabled = false;
                    return;
                }

                int keep = (PeriodFilter.SelectedItem as PeriodListItem)?.Id ?? 0;
                var periods = await _api.GetPeriodsAsync(zone.Id);
                periods.Insert(0, new PeriodListItem { Id = 0 });
                PeriodFilter.ItemsSource = periods;
                PeriodFilter.SelectedItem = periods.FirstOrDefault(p => p.Id == keep) ?? periods[0];
                PeriodFilter.IsEnabled = true;
            }
            catch (Exception ex)
            {
                CountLabel.Text = $"A szerver nem érhető el: {ex.Message}";
            }
            finally { _loading = false; }
        }

        private async Task RefreshAsync()
        {
            LoadingIndicator.IsRunning = true;
            LoadingIndicator.IsVisible = true;
            try
            {
                var zone = ZoneFilter.SelectedItem as ZoneItem;
                int? zoneId = zone == null || zone.Id == 0 ? null : zone.Id;

                var period = PeriodFilter.SelectedItem as PeriodListItem;
                int? periodId = period == null || period.Id == 0 ? null : period.Id;

                bool? other = OtherOnly.IsToggled ? true : null;

                var scans = await _api.GetScansAsync(zoneId, periodId, other, ShowVoided.IsToggled);
                _scans.Clear();
                foreach (var scan in scans.Where(s => !SurplusOnly.IsToggled || s.IsSurplus))
                    _scans.Add(Prepare(scan));
                UpdateCount();
            }
            catch (Exception ex)
            {
                CountLabel.Text = $"A szerver nem érhető el: {ex.Message}";
            }
            finally
            {
                LoadingIndicator.IsRunning = false;
                LoadingIndicator.IsVisible = false;
            }
        }

        private async Task ReloadAsync()
        {
            await LoadPeriodsAsync();
            await RefreshAsync();
        }

        private ScanItem Prepare(ScanItem scan)
        {
            scan.CanVoid = _session.CanVoidScan(scan.UserId);
            return scan;
        }

        private async void OnVoidClicked(object? sender, EventArgs e)
        {
            if ((sender as BindableObject)?.BindingContext is not ScanItem scan)
                return;

            var reason = await DisplayPromptAsync("Beolvasás visszavonása",
                $"Biztosan visszavonod ezt a beolvasást?\n{scan.Title} · {scan.ScannedQuantity} db\n\nIndoklás (nem kötelező):",
                "Visszavonás", "Mégse", "pl. véletlen dupla beolvasás", 200);
            if (reason == null)
                return;

            try
            {
                var (result, error) = await _api.VoidScanAsync(scan.Id, string.IsNullOrWhiteSpace(reason) ? null : reason.Trim());
                if (result == null)
                {
                    await DisplayAlert("Nem sikerült visszavonni", error ?? "Ismeretlen hiba.", "OK");
                    return;
                }

                await ReloadAsync();
                await DisplayAlert("Visszavonva",
                    $"{scan.AssetName}: ebben az időszakban most {result.ScannedTotal} db van beolvasva.", "OK");
            }
            catch (Exception ex)
            {
                await DisplayAlert("Hiba", $"A szerver nem érhető el: {ex.Message}", "OK");
            }
        }

        private void UpdateCount() => CountLabel.Text = $"{_scans.Count} beolvasás";

        private void UpdateLiveLabel()
        {
            LiveLabel.Text = _realtime.IsConnected ? "● Élő frissítés" : "○ Nincs élő kapcsolat";
            LiveLabel.TextColor = _realtime.IsConnected ? Color.FromArgb("#2E7D32") : Colors.Gray;
        }

        private async void OnZoneFilterChanged(object? sender, EventArgs e)
        {
            if (_loading) return;
            // körzetváltáskor az időszak-szűrő nullázódik
            PeriodFilter.SelectedItem = null;
            await LoadPeriodsAsync();
            await RefreshAsync();
        }

        private async void OnFilterChanged(object? sender, EventArgs e)
        {
            if (_loading) return;
            await RefreshAsync();
        }
    }
}