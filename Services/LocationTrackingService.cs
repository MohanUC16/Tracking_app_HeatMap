using LocationHeatmap.Models;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Devices.Sensors;

namespace LocationHeatmap.Services;

public sealed class LocationTrackingService
{
    private static readonly TimeSpan SampleInterval = TimeSpan.FromSeconds(10);
    private readonly LocationDatabase _database;

    public LocationTrackingService(LocationDatabase database)
    {
        _database = database;
    }

    public async Task StartAsync(
        Func<LocationSample, Task> onSampleRecorded,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(onSampleRecorded);

        var permission = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
        if (permission != PermissionStatus.Granted)
        {
            permission = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
        }

        if (permission != PermissionStatus.Granted)
        {
            throw new UnauthorizedAccessException(
                "Location permission is required to record location samples.");
        }

        using var timer = new PeriodicTimer(SampleInterval);
        do
        {
            var location = await Geolocation.Default.GetLocationAsync(
                new GeolocationRequest(GeolocationAccuracy.Best, SampleInterval),
                cancellationToken);

            if (location is not null)
            {
                var sample = new LocationSample
                {
                    Latitude = location.Latitude,
                    Longitude = location.Longitude,
                    AccuracyMeters = location.Accuracy ?? 0,
                    RecordedAtUnixMilliseconds = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
                };

                await _database.SaveAsync(sample);
                await onSampleRecorded(sample);
            }
        }
        while (await timer.WaitForNextTickAsync(cancellationToken));
    }
}
