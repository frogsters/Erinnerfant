# Erinnerfant

Cross-platform .NET MAUI app for seniors to log daily events and reinforce memory through simple recall questions.

## MVP Features

- Initial setup with name
- Daily event logging (text / voice placeholder)
- Next-day recall of yesterday's events
- Upcoming appointments overview
- Senior-friendly large UI

## Tech Stack

- .NET 8 + MAUI
- MVVM with CommunityToolkit.Mvvm
- SQLite (local-first)
- English code, German UI

## Build

Requires .NET 8 SDK + MAUI workload:

```bash
dotnet workload install maui
dotnet build
```

## Project Structure

- `Models/` – Domain entities
- `Data/` – SQLite service
- `Services/` – Calendar abstraction
- `ViewModels/` – MVVM logic
- `Views/` – XAML pages
