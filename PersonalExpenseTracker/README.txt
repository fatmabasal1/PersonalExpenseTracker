This project switched to SQLite for local data storage.

To run successfully you must add a reference to the System.Data.SQLite ADO.NET provider.

Option A (recommended): Install System.Data.SQLite via NuGet in Visual Studio (Package Manager UI) targeting .NET Framework 4.7.2:
- Search for 'System.Data.SQLite.Core' and install version compatible with .NET Framework (e.g., 1.0.115.5).

Option B: Use the bundled packages.config and restore packages via NuGet Package Manager.

After adding the provider, build and run. The app creates App_Data\expenses.db on first run.
