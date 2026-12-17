using DevTeamPerformanceTracker.Models;
using Npgsql;

namespace DevTeamPerformanceTracker.Data;

/// <summary>
/// All database access lives here. Reads go through the PostgreSQL
/// functions (fn_get_projects, fn_get_developers, fn_project_committed_salary)
/// so the C# code is not full of embedded SELECT statements (Part B #6).
/// </summary>
public sealed class DeveloperRepository
{
    private readonly string _connectionString;

    public DeveloperRepository(string connectionString)
        => _connectionString = connectionString;

    private NpgsqlConnection Open()
    {
        var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        return conn;
    }

    /// <summary>Confirms the app can reach the database on startup.</summary>
    public void TestConnection()
    {
        using var conn = Open();
    }

    // ---------------------------------------------------------------
    //  Projects (fixed) - read via fn_get_projects()
    // ---------------------------------------------------------------
    public List<Project> GetProjects()
    {
        var result = new List<Project>();
        using var conn = Open();
        using var cmd = new NpgsqlCommand("SELECT * FROM fn_get_projects();", conn);
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            result.Add(new Project(
                r.GetInt32(r.GetOrdinal("id_project")),
                r.GetString(r.GetOrdinal("project_name")),
                r.GetString(r.GetOrdinal("client")),
                r.GetDecimal(r.GetOrdinal("budget"))));
        }
        return result;
    }

    // ---------------------------------------------------------------
    //  Developers - read via fn_get_developers()
    // ---------------------------------------------------------------
    public List<Developer> GetDevelopers()
    {
        var result = new List<Developer>();
        using var conn = Open();
        using var cmd = new NpgsqlCommand("SELECT * FROM fn_get_developers();", conn);
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            var project = new Project(
                r.GetInt32(r.GetOrdinal("id_project")),
                r.GetString(r.GetOrdinal("project_name")),
                r.GetString(r.GetOrdinal("client")),
                r.GetDecimal(r.GetOrdinal("budget")));

            // Polymorphic creation: factory returns the right subclass.
            result.Add(Developer.Create(
                r.GetInt32(r.GetOrdinal("id_dev")),
                r.GetString(r.GetOrdinal("dev_name")),
                project,
                r.GetString(r.GetOrdinal("contract_status")),
                r.GetInt32(r.GetOrdinal("features_completed")),
                r.GetInt32(r.GetOrdinal("bug_count"))));
        }
        return result;
    }

    // ---------------------------------------------------------------
    //  Budget guard - committed salary already on a project (via function)
    // ---------------------------------------------------------------
    public decimal GetCommittedSalary(int projectId, int? excludeDevId = null)
    {
        using var conn = Open();
        using var cmd = new NpgsqlCommand(
            "SELECT fn_project_committed_salary(@p, @ex);", conn);
        cmd.Parameters.AddWithValue("p", projectId);
        cmd.Parameters.AddWithValue("ex", (object?)excludeDevId ?? DBNull.Value);
        var value = cmd.ExecuteScalar();
        return value is decimal d ? d : 0m;
    }

    // ---------------------------------------------------------------
    //  Writes - parameterized commands (never store Score/TotalSalary)
    // ---------------------------------------------------------------
    public int Insert(string name, int projectId, string contractStatus, int features, int bugs)
    {
        using var conn = Open();
        using var cmd = new NpgsqlCommand(
            @"INSERT INTO developer
                  (dev_name, id_project, contract_status, features_completed, bug_count)
              VALUES (@name, @proj, @status, @feat, @bugs)
              RETURNING id_dev;", conn);
        cmd.Parameters.AddWithValue("name", name);
        cmd.Parameters.AddWithValue("proj", projectId);
        cmd.Parameters.AddWithValue("status", contractStatus);
        cmd.Parameters.AddWithValue("feat", features);
        cmd.Parameters.AddWithValue("bugs", bugs);
        return (int)(cmd.ExecuteScalar() ?? 0);
    }

    public void Update(int devId, string name, int projectId, string contractStatus, int features, int bugs)
    {
        using var conn = Open();
        using var cmd = new NpgsqlCommand(
            @"UPDATE developer SET
                  dev_name           = @name,
                  id_project         = @proj,
                  contract_status    = @status,
                  features_completed = @feat,
                  bug_count          = @bugs
              WHERE id_dev = @id;", conn);
        cmd.Parameters.AddWithValue("name", name);
        cmd.Parameters.AddWithValue("proj", projectId);
        cmd.Parameters.AddWithValue("status", contractStatus);
        cmd.Parameters.AddWithValue("feat", features);
        cmd.Parameters.AddWithValue("bugs", bugs);
        cmd.Parameters.AddWithValue("id", devId);
        cmd.ExecuteNonQuery();
    }

    public void Delete(int devId)
    {
        using var conn = Open();
        using var cmd = new NpgsqlCommand("DELETE FROM developer WHERE id_dev = @id;", conn);
        cmd.Parameters.AddWithValue("id", devId);
        cmd.ExecuteNonQuery();
    }
}
