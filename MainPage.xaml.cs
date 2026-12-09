using LocationHeatmap.Models;
using LocationHeatmap.Services;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls.Maps;
using Microsoft.Maui.Devices.Sensors;
using Microsoft.Maui.Maps;

namespace LocationHeatmap;

public partial class MainPage : ContentPage
{
    private static readonly Location DefaultMapCenter = new(37.3688, -122.0363);
    private const int MaximumInMemorySamples = 750;
    private const int MaximumVisibleSamples = 250;
    private readonly LocationDatabase _database;
    private readonly LocationTrackingService _trackingService;
    private List<LocationSample> _samples = [];
    private int _totalSamples;
    private CancellationTokenSource? _trackingCancellation;
    private Task? _trackingTask;
    private bool _centeredForTrackingSession;

    public MainPage(LocationDatabase database, LocationTrackingService trackingService)
    {
        InitializeComponent();
        _database = database;
        _trackingService = trackingService;
        HeatMap.MoveToRegion(MapSpan.FromCenterAndRadius(
            DefaultMapCenter,
            Distance.FromKilometers(3)));
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        try
        {
            _samples = (await _database.GetRecentAsync()).ToList();
            _totalSamples = await _database.GetCountAsync();
            RefreshMap();
            if (_samples.Count > 0)
            {
                CenterMapOn(_samples[^1]);
            }
        }
        catch (Exception exception)
        {
            await DisplayAlert("Unable to load locations", exception.Message, "OK");
        }
    }

    private async void OnTrackingClicked(object sender, EventArgs e)
    {
        if (_trackingCancellation is not null)
        {
            _trackingCancellation.Cancel();
            if (_trackingTask is not null)
            {
                await _trackingTask;
            }

            return;
        }

        var cancellation = new CancellationTokenSource();
        _trackingCancellation = cancellation;
        _centeredForTrackingSession = false;
        TrackingButton.Text = "Stop tracking";
        StatusLabel.Text = "Starting location tracking…";
        _trackingTask = CaptureLocationsAsync(cancellation);
    }

    private async Task CaptureLocationsAsync(CancellationTokenSource cancellation)
    {
        try
        {
            await _trackingService.StartAsync(HandleLocationAsync, cancellation.Token);
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            await DisplayAlert("Tracking stopped", exception.Message, "OK");
        }
        finally
        {
            if (ReferenceEquals(_trackingCancellation, cancellation))
            {
                _trackingCancellation = null;
                _trackingTask = null;
                cancellation.Dispose();
                TrackingButton.Text = "Start tracking";
                StatusLabel.Text = "Ready to record your route";
            }
        }
    }

    private async Task HandleLocationAsync(LocationSample sample)
    {
        await MainThread.InvokeOnMainThreadAsync(() =>
        {
            _samples.Add(sample);
            _totalSamples++;
            if (_samples.Count > MaximumInMemorySamples)
            {
                _samples.RemoveRange(0, _samples.Count - MaximumInMemorySamples);
            }

            RefreshMap();
            if (!_centeredForTrackingSession)
            {
                CenterMapOn(sample);
                _centeredForTrackingSession = true;
            }

            StatusLabel.Text = $"Last saved {DateTime.Now:t} · ±{sample.AccuracyMeters:0} m";
        });
    }

    private void OnCenterClicked(object sender, EventArgs e)
    {
        if (_samples.Count == 0)
        {
            HeatMap.MoveToRegion(MapSpan.FromCenterAndRadius(
                DefaultMapCenter,
                Distance.FromKilometers(1)));
            return;
        }

        CenterMapOn(_samples[^1]);
    }

    private void CenterMapOn(LocationSample sample)
    {
        var location = new Location(sample.Latitude, sample.Longitude);
        HeatMap.MoveToRegion(MapSpan.FromCenterAndRadius(location, Distance.FromKilometers(1)));
    }

    private async void OnClearClicked(object sender, EventArgs e)
    {
        if (_trackingCancellation is not null)
        {
            await DisplayAlert("Tracking is active", "Stop tracking before clearing saved locations.", "OK");
            return;
        }

        var confirmed = await DisplayAlert(
            "Clear location history",
            "Delete all saved locations from this device?",
            "Clear",
            "Cancel");
        if (!confirmed)
        {
            return;
        }

        try
        {
            await _database.DeleteAllAsync();
            _samples.Clear();
            _totalSamples = 0;
            RefreshMap();
            StatusLabel.Text = "Location history cleared";
        }
        catch (Exception exception)
        {
            await DisplayAlert("Unable to clear locations", exception.Message, "OK");
        }
    }

    private void RefreshMap()
    {
        HeatMap.MapElements.Clear();
        HeatMap.Pins.Clear();

        CountLabel.Text = $"{_totalSamples:N0} saved location{(_totalSamples == 1 ? "" : "s")}";
        var visibleSamples = _samples.TakeLast(MaximumVisibleSamples).ToList();
        if (visibleSamples.Count == 0)
        {
            return;
        }

        var route = new Polyline
        {
            StrokeColor = Color.FromArgb("#D13B60"),
            StrokeWidth = 4
        };
        foreach (var sample in visibleSamples)
        {
            route.Geopath.Add(new Location(sample.Latitude, sample.Longitude));
        }

        HeatMap.MapElements.Add(route);

        // Layer soft circles so repeated visits appear warmer than isolated samples.
        foreach (var sample in visibleSamples)
        {
            var point = new Location(sample.Latitude, sample.Longitude);
            HeatMap.MapElements.Add(CreateHeatCircle(point, 100, "#302D6CDF"));
            HeatMap.MapElements.Add(CreateHeatCircle(point, 55, "#40297FE8"));
            HeatMap.MapElements.Add(CreateHeatCircle(point, 25, "#503C6BEA"));
        }

        var latest = visibleSamples[^1];
        HeatMap.Pins.Add(new Pin
        {
            Label = "Latest location",
            Location = new Location(latest.Latitude, latest.Longitude),
            Type = PinType.Place
        });
    }

    private static Circle CreateHeatCircle(Location center, double radiusMeters, string color) =>
        new()
        {
            Center = center,
            Radius = Distance.FromMeters(radiusMeters),
            FillColor = Color.FromArgb(color),
            StrokeColor = Color.FromArgb("#402D6CDF"),
            StrokeWidth = 1
        };
}
