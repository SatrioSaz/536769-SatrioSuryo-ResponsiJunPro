namespace DevTeamPerformanceTracker.Models;

/// <summary>
/// Abstraction + encapsulation.
/// Developer is the abstract base. It holds the shared, encapsulated state
/// (private fields exposed through properties) and declares the two pieces
/// of behaviour that differ per contract type: Score and TotalSalary.
///
/// Polymorphism: the UI holds a List&lt;Developer&gt; and calls Score /
/// TotalSalary without knowing whether each item is a FulltimeDeveloper
/// or a FreelanceDeveloper. The right formula runs at runtime.
/// </summary>
public abstract class Developer
{
    // ---- encapsulated state ----
    private string _name;
    private int _featuresCompleted;
    private int _bugCount;

    public int Id { get; }
    public Project Project { get; }

    public string Name
    {
        get => _name;
        set => _name = string.IsNullOrWhiteSpace(value)
            ? throw new ArgumentException("Developer name cannot be empty.")
            : value.Trim();
    }

    public int FeaturesCompleted
    {
        get => _featuresCompleted;
        set => _featuresCompleted = value < 0
            ? throw new ArgumentException("Features completed cannot be negative.")
            : value;
    }

    public int BugCount
    {
        get => _bugCount;
        set => _bugCount = value < 0
            ? throw new ArgumentException("Bug count cannot be negative.")
            : value;
    }

    protected Developer(int id, string name, Project project, int featuresCompleted, int bugCount)
    {
        Id = id;
        Project = project;
        _name = name;                 // validated via property below
        Name = name;
        FeaturesCompleted = featuresCompleted;
        BugCount = bugCount;
    }

    /// <summary>Contract label stored in the DB ("fulltime"/"freelance").</summary>
    public abstract string ContractStatus { get; }

    /// <summary>
    /// Performance score. Never below 0 (clamped by each subclass).
    /// Computed on demand - never stored in the database.
    /// </summary>
    public abstract double Score { get; }

    /// <summary>
    /// Total salary in Rupiah. Computed on demand - never stored.
    /// </summary>
    public abstract decimal TotalSalary { get; }

    /// <summary>
    /// Factory so the data layer can build the right subclass from a row.
    /// </summary>
    public static Developer Create(
        int id, string name, Project project,
        string contractStatus, int featuresCompleted, int bugCount)
    {
        return contractStatus.Trim().ToLowerInvariant() switch
        {
            "fulltime" => new FulltimeDeveloper(id, name, project, featuresCompleted, bugCount),
            "freelance" => new FreelanceDeveloper(id, name, project, featuresCompleted, bugCount),
            _ => throw new ArgumentException($"Unknown contract status: '{contractStatus}'.")
        };
    }
}
