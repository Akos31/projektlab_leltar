using System.Collections.ObjectModel;
using InventoryApp.Client.Models;
using InventoryApp.Client.Services;

namespace InventoryApp.Client
{
    public partial class ResultPage : ContentPage
    {
        private const int PageSize = 100;

        private readonly ApiService _api;
        private readonly ObservableCollection<PeriodResultItem> _items = new();
        private string _category = ResultCategories.All;
        private int _totalCount;
        private bool _loading;
        private CancellationTokenSource? _searchCts;

        public ResultPage(ApiService api)
        {
            InitializeComponent();
            _api = api;
            ResultList.ItemsSource = _items;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await LoadZonesAsync();
        }

        private async Task LoadZonesAsync()
        {
            try
            {
                var keep = (ZonePicker.SelectedItem as ZoneItem)?.Id;
                var zones = await _api.GetZonesAsync(true);

                _loading = true;
                ZonePicker.ItemsSource = zones;
                ZonePicker.SelectedItem = zones.FirstOrDefault(z => z.Id == keep)
                                          ?? zones.FirstOrDefault(z => z.OpenPeriodId != null)
                                          ?? zones.FirstOrDefault();
                _loading = false;

                await LoadPeriodsAsync();
            }
            catch (Exception ex)
            {
                _loading = false;
                InfoLabel.Text = $"A szerver nem érhető el: {ex.Message}";
            }
        }

        private async Task LoadPeriodsAsync()
        {
            if (ZonePicker.SelectedItem is not ZoneItem zone)
                return;

            var keep = (PeriodPicker.SelectedItem as PeriodListItem)?.Id;
            var periods = await _api.GetPeriodsAsync(zone.Id);

            _loading = true;
            PeriodPicker.ItemsSource = periods;
            PeriodPicker.SelectedItem = periods.FirstOrDefault(p => p.Id == keep) ?? periods.FirstOrDefault();
            _loading = false;

            if (periods.Count == 0)
            {
                ClearResult("Ebben a körzetben még nem volt leltári időszak.");
                return;
            }

            await LoadPageAsync(true);
        }

        private async Task LoadPageAsync(bool reset)
        {
            if (PeriodPicker.SelectedItem is not PeriodListItem period)
                return;

            if (reset)
                _items.Clear();

            SetBusy(true);
            try
            {
                var category = _category == ResultCategories.All ? null : _category;
                var (result, error) = await _api.GetPeriodResultAsync(
                    period.Id, category, SearchEntry.Text?.Trim(), _items.Count, PageSize);
                if (result == null)
                {
                    InfoLabel.Text = error ?? "Nem sikerült betölteni az eredményt.";
                    return;
                }

                if (reset)
                    _items.Clear();
                foreach (var item in result.Items)
                    _items.Add(item);
                _totalCount = result.TotalCount;
                ShowSummary(result);
            }
            catch (Exception ex)
            {
                InfoLabel.Text = $"A szerver nem érhető el: {ex.Message}";
            }
            finally
            {
                SetBusy(false);
            }
        }

        private void ShowSummary(PeriodResult result)
        {
            var s = result.Summary;
            InfoLabel.Text = $"{result.Period.Display} · elvárt: {s.ExpectedQuantity} db · beolvasva: {s.ScannedQuantity} db";
            FilterArea.IsVisible = true;
            ExportButton.IsEnabled = true;
            CountLabel.Text = $"{_items.Count} / {_totalCount} eszköz";
            EmptyLabel.Text = "Nincs a szűrésnek megfelelő eszköz.";

            var tiles = new List<(string Key, int Count)>
            {
                (ResultCategories.All, s.Total),
                ("notScanned", s.NotScanned),
                ("missing", s.Missing),
                ("surplus", s.Surplus),
                ("otherZone", s.OtherZone),
                ("found", s.Found),
                ("inactive", s.Inactive)
            };

            BindableLayout.SetItemsSource(TilesLayout, tiles.Select(t => new CompareTile
            {
                Key = t.Key,
                Label = ResultCategories.Label(t.Key),
                Count = t.Count,
                Accent = ResultCategories.ColorOf(t.Key),
                IsSelected = t.Key == _category
            }).ToList());
        }

        private void ClearResult(string message)
        {
            _items.Clear();
            _totalCount = 0;
            FilterArea.IsVisible = false;
            LoadMoreButton.IsVisible = false;
            ExportButton.IsEnabled = false;
            InfoLabel.Text = message;
        }

        private async void OnExport(object? sender, EventArgs e)
        {
            if (PeriodPicker.SelectedItem is not PeriodListItem period)
                return;

            ExportButton.IsEnabled = false;
            try
            {
                var (content, fileName, error) = await _api.ExportPeriodAsync(period.Id);
                if (content == null)
                {
                    await DisplayAlert("Sikertelen exportálás", error ?? "Ismeretlen hiba.", "OK");
                    return;
                }

                await SaveExportAsync(fileName ?? $"leltar_{period.Id}.xlsx", content);
            }
            catch (Exception ex)
            {
                await DisplayAlert("Sikertelen exportálás", $"A fájl nem menthető: {ex.Message}", "OK");
            }
            finally
            {
                ExportButton.IsEnabled = true;
            }
        }

        private async Task SaveExportAsync(string fileName, byte[] content)
        {
            if (DeviceInfo.Platform != DevicePlatform.WinUI)
            {
                var temp = Path.Combine(FileSystem.CacheDirectory, fileName);
                await File.WriteAllBytesAsync(temp, content);
                await Share.Default.RequestAsync(new ShareFileRequest("Leltári riport", new ShareFile(temp)));
                return;
            }

            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            Directory.CreateDirectory(folder);
            var path = Path.Combine(folder, fileName);
            for (var n = 2; File.Exists(path); n++)
                path = Path.Combine(folder, $"{Path.GetFileNameWithoutExtension(fileName)} ({n}){Path.GetExtension(fileName)}");

            await File.WriteAllBytesAsync(path, content);
            if (await DisplayAlert("Sikeres exportálás", $"A fájl mentve ide:\n{path}", "Megnyitás", "OK"))
                await Launcher.Default.OpenAsync(new OpenFileRequest("Leltári riport", new ReadOnlyFile(path)));
        }

        private void SetBusy(bool busy)
        {
            Busy.IsRunning = busy;
            Busy.IsVisible = busy;
            LoadMoreButton.IsVisible = !busy && _items.Count < _totalCount;
        }

        private async void OnZoneChanged(object? sender, EventArgs e)
        {
            if (_loading) return;
            try { await LoadPeriodsAsync(); }
            catch (Exception ex) { InfoLabel.Text = $"A szerver nem érhető el: {ex.Message}"; }
        }

        private async void OnPeriodChanged(object? sender, EventArgs e)
        {
            if (_loading) return;
            await LoadPageAsync(true);
        }

        private async void OnTileTapped(object? sender, TappedEventArgs e)
        {
            if ((sender as BindableObject)?.BindingContext is not CompareTile tile) return;
            _category = tile.Key;
            await LoadPageAsync(true);
        }

        private async void OnSearchChanged(object? sender, TextChangedEventArgs e)
        {
            _searchCts?.Cancel();
            var cts = _searchCts = new CancellationTokenSource();
            try
            {
                await Task.Delay(400, cts.Token);
            }
            catch (TaskCanceledException)
            {
                return;
            }
            await LoadPageAsync(true);
        }

        private async void OnLoadMore(object? sender, EventArgs e) => await LoadPageAsync(false);
    }
}
