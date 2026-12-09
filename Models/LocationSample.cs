using SQLite;

namespace LocationHeatmap.Models;

[Table("LocationSamples")]
public sealed class LocationSample
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    public double Latitude { get; set; }

    public double Longitude { get; set; }

    public double AccuracyMeters { get; set; }

    public long RecordedAtUnixMilliseconds { get; set; }
}
