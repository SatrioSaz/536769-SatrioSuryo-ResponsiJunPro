using DevTeamPerformanceTracker.Data;

namespace DevTeamPerformanceTracker;

internal static class Program
{
    /// <summary>
    /// Connection string. Edit appsettings.txt (next to the .exe) to match
    /// your PostgreSQL login, or change the fallback default below.
    /// </summary>
    public static string GetConnectionString()
    {
        const string fallback =
            "Host=localhost;Port=5432;Database=devtracker;Username=postgres;Password=postgres";

        try
        {
            string path = Path.Combine(AppContext.BaseDirectory, "appsettings.txt");
            if (File.Exists(path))
            {
                foreach (var line in File.ReadAllLines(path))
                {
                    var trimmed = line.Trim();
                    if (trimmed.Length > 0 && !trimmed.StartsWith('#'))
                        return trimmed;
                }
            }
        }
        catch
        {
            // fall through to the default
        }
        return fallback;
    }

    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

        var repository = new DeveloperRepository(GetConnectionString());

        try
        {
            repository.TestConnection();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                "Cannot connect to PostgreSQL.\n\n" +
                "1. Make sure PostgreSQL is running.\n" +
                "2. Run database/setup.sql to create the schema.\n" +
                "3. Fix the connection string in appsettings.txt.\n\n" +
                "Details: " + ex.Message,
                "Database connection failed",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        Application.Run(new MainForm(repository));
    }
}
