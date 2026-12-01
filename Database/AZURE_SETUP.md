# Moving the kiosk database to Azure SQL

The app is already prepared. You only need to create the database in Azure and give the app
its connection string. The Azure portal changes its screens from time to time, so names below
may differ slightly.

## 1. Create the database in the Azure portal

1. Go to <https://portal.azure.com> and sign in, or create a free Azure account.
2. Search for **SQL databases** and click **Create**.
   If you see a banner like **"Want to try Azure SQL Database for free?" → Apply offer**, click it.
3. **Basics** tab
   - Resource group: **Create new** → `touchscreen-rg`
   - Database name: `touchscreen-app-db`
   - Server: **Create new**
     - Server name: something unique, e.g. `grillhouse-sql-2026` (becomes `grillhouse-sql-2026.database.windows.net`)
     - Location: the region closest to your kiosks (e.g. *East Asia*, *Korea Central* or *Japan East*)
     - Authentication method: **Use SQL authentication**
     - Server admin login + password: choose them and **save them somewhere safe**
   - Want to use SQL elastic pool: **No**
   - Free offer: when the free monthly limit is used up, choose **auto-pause until next month** (no surprise charges)
4. **Networking** tab
   - Connectivity method: **Public endpoint**
   - Add current client IP address: **Yes** (lets this PC connect)
5. **Review + create** → **Create**, then wait for the deployment to finish (a few minutes).

## 2. Create the tables in the cloud database

Run this from the project folder (`C:\Users\User\Desktop\touch-screen-ordering`).
Leave out the password; sqlcmd will ask for it, so it doesn't end up in your command history.

```powershell
sqlcmd -S tcp:YOUR-SERVER.database.windows.net,1433 -d touchscreen-app-db -U YOUR-ADMIN-LOGIN -f 65001 -i Database\01_create_tables.sql,Database\02_seed_menu.sql
```

You should see `Tables created / verified.` and `Menu data seeded.`

## 3. Point the app at the cloud database

1. In the `TouchScreenOrdering` folder, copy `appsettings.Local.example.json` to **`appsettings.Local.json`**.
2. Fill in your server name, database name, login and password.
   (In the portal: your database → **Connection strings** → **ADO.NET (SQL authentication)** shows the exact string.)
3. `appsettings.Local.json` is in `.gitignore`, so the password never goes to Git.

Instead of the file you can also set the `TOUCHSCREEN_DB` environment variable to the connection string.
The app uses, in order: `TOUCHSCREEN_DB` → `appsettings.Local.json` → `appsettings.json` (local SQL Server).

## 4. Test the connection

```powershell
dotnet run --project TouchScreenOrdering -- --test-db
```

A message box shows **Connected**, the server, and how many tables it found (10), or the error.

## Common problems

| Message | Fix |
|---|---|
| `Client with IP address 'x.x.x.x' is not allowed to access the server` | Portal → your **SQL server** → **Networking** → **Add a firewall rule** for that IP. Each kiosk's internet IP needs a rule. |
| `Login failed for user` | Wrong login or password in `appsettings.Local.json`. |
| First connection is slow or times out | The free database pauses when idle and takes up to about a minute to wake up. The connection string already allows 60 seconds; just try again. |
| `The server was not found` | Check the server name ends with `.database.windows.net`. |
