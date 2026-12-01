using System.Text.Json;
using Microsoft.Data.SqlClient;

namespace TouchScreenOrdering
{
    /// <summary>
    /// Opens connections to the kiosk database. The connection string is NOT kept in code.
    /// It is read from the first of these that has one:
    ///   1. the TOUCHSCREEN_DB environment variable
    ///   2. appsettings.Local.json next to the exe (your real / cloud settings, never committed to Git)
    ///   3. appsettings.json next to the exe (safe defaults: the local SQL Server)
    /// </summary>
    public static class Db
    {
        public const string EnvironmentVariable = "TOUCHSCREEN_DB";

        private static readonly Lazy<string> Cached = new(Load);

        public static string ConnectionString => Cached.Value;

        public static SqlConnection Open()
        {
            var conn = new SqlConnection(ConnectionString);
            conn.Open();
            return conn;
        }

        /// <summary>Connects and reports where it landed, or why it failed. Run the app with --test-db.</summary>
        public static string Test()
        {
            var csb = new SqlConnectionStringBuilder(ConnectionString);
            string target = $"Server: {csb.DataSource}\nDatabase: {csb.InitialCatalog}\nSettings from: {Source}";
            try
            {
                using var conn = Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "SELECT COUNT(*) FROM sys.tables";
                int tables = (int)cmd.ExecuteScalar()!;
                return $"Connected.\n\n{target}\nTables: {tables}";
            }
            catch (Exception ex)
            {
                return $"Connection failed.\n\n{target}\n\n{ex.Message}";
            }
        }

        public static string Source { get; private set; } = "";

        private static string Load()
        {
            var fromEnv = Environment.GetEnvironmentVariable(EnvironmentVariable);
            if (!string.IsNullOrWhiteSpace(fromEnv))
            {
                Source = $"{EnvironmentVariable} environment variable";
                return fromEnv;
            }

            foreach (var file in new[] { "appsettings.Local.json", "appsettings.json" })
            {
                var path = Path.Combine(AppContext.BaseDirectory, file);
                if (!File.Exists(path))
                    continue;
                using var doc = JsonDocument.Parse(File.ReadAllText(path),
                    new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
                if (doc.RootElement.TryGetProperty("ConnectionStrings", out var cs)
                    && cs.TryGetProperty("Default", out var value)
                    && !string.IsNullOrWhiteSpace(value.GetString()))
                {
                    Source = file;
                    return value.GetString()!;
                }
            }

            throw new InvalidOperationException(
                "No database connection string found. Add ConnectionStrings:Default to appsettings.json " +
                $"or appsettings.Local.json, or set the {EnvironmentVariable} environment variable.");
        }
    }
}
