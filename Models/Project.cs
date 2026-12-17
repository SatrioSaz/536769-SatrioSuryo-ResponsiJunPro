namespace DevTeamPerformanceTracker.Models;

/// <summary>
/// A fixed project the developers work on (Figure 2 data).
/// Encapsulation: fields are exposed through read-only properties.
/// </summary>
public sealed class Project
{
    public int Id { get; }
    public string Name { get; }
    public string Client { get; }
    public decimal Budget { get; }

    public Project(int id, string name, string client, decimal budget)
    {
        Id = id;
        Name = name;
        Client = client;
        Budget = budget;
    }

    // Shown as the dropdown text.
    public override string ToString() => Name;
}
