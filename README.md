# Location Heatmap (.NET MAUI)

A cross-platform .NET MAUI sample that records foreground location samples in a
local SQLite database and visualizes the route with native map elements and
translucent heat circles.

## Features

- Requests location permission only when tracking starts.
- Stores latitude, longitude, accuracy, and UTC capture time locally.
- Samples the user's location every 10 seconds while tracking is active.
- Draws a route, latest-location pin, and layered translucent circles on the
  .NET MAUI Maps control.
- Centers on the most recent saved or newly captured location.
- Lets the user explicitly clear saved history.

## Setup and run

1. Install the .NET MAUI workload for the selected target platform.
2. On Android, replace `YOUR_GOOGLE_MAPS_API_KEY` in
   `Platforms/Android/AndroidManifest.xml` with a Maps SDK for Android key.
   Do not commit a production API key; restrict it to the app's package and
   signing certificate.
3. Open `LocationHeatmap.csproj` in Visual Studio or run it with the MAUI
   workload installed:

   ```sh
   dotnet build LocationHeatmap.csproj -f net9.0-android
   dotnet build LocationHeatmap.csproj -f net9.0-ios
   ```

Location samples are stored in the app's private data directory. Tracking is
foreground-only and stops when the user taps **Stop tracking**.

## Project layout

- `MainPage.xaml` and `MainPage.xaml.cs` — map UI, controls, and heat overlays.
- `Services/LocationTrackingService.cs` — permission request and periodic GPS sampling.
- `Services/LocationDatabase.cs` — SQLite persistence.
- `Models/LocationSample.cs` — persisted location record.
- `Platforms/Android/AndroidManifest.xml` — Android permissions and Maps key.
- `Platforms/iOS/Info.plist` — iOS location permission purpose text.
- `Artifacts/location-heatmap-simulator.png` — screenshot captured from the running iOS simulator. Its saved route uses simulator-only sample records, not a real user's GPS history.

## Repository

<https://github.com/MohanUC16/Tracking_app_HeatMap>
