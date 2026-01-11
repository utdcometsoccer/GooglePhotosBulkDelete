# GooglePhotosBulkDelete

A minimal .NET 8 console application scaffolded to serve as the foundation for a Google Photos bulk deletion utility.

## Prerequisites
- .NET SDK 8.0 installed: https://dotnet.microsoft.com/download
- Optional: .NET SDK 10.0 (for net10.0 target)

## Quick Start
```bash
# From the project directory
dotnet run
```

## Build
dotnet build -c Release -f net8.0

# If you have .NET 10 SDK installed, you can also target net10.0
dotnet build -c Release -f net10.0
dotnet restore
dotnet build -c Release
```

## Run
```bash
# Run the built binary
./bin/Release/net8.0/GooglePhotosBulkDelete.exe
dotnet run --project GooglePhotosBulkDelete.csproj -- -h

# With filters (examples)
# Or run via the project
dotnet run --project GooglePhotosBulkDelete.csproj

# With filters (examples)
dotnet run -- --dry-run
dotnet run -- --album "Vacation"
dotnet run -- --from 2024-01-01 --to 2024-12-31
- `--album <name>`: Filter deletion to items matching the album/search term.
- `--from yyyy-MM-dd`: Filter to items on/after the given date.
- `--to yyyy-MM-dd`: Filter to items on/before the given date.
- `--dry-run`: Do not delete; only report how many items would be affected.
- `-h | --help`: Show usage and options.

Note: The project is multi-targeted (`net8.0;net10.0`). Building for `net10.0` requires the .NET 10 SDK installed.

## Next Steps
- Implement authentication and API client logic for Google Photos.
- Add command-line options (e.g., date range, album filter, dry-run).
- Write unit tests and add CI.
 
## CLI Options
- `--album <name>`: Filter deletion to items matching the album/search term.
- `--from yyyy-MM-dd`: Filter to items on/after the given date.
- `--to yyyy-MM-dd`: Filter to items on/before the given date.
- `--dry-run`: Do not delete; only report how many items would be affected.
- `-h | --help`: Show usage and options.

Notes:
- Filters navigate to the Google Photos search page using your terms and date range.
- Log in manually when prompted; the script operates on the current view.
