namespace DevTeamPerformanceTracker.Models;

/// <summary>
/// Inheritance: a permanent employee.
/// Score    = 10 * Features - 5 * Bugs          (clamped at 0)
/// Salary   = BaseSalary + Score * Rp20,000     (BaseSalary = Rp5,000,000)
/// </summary>
public sealed class FulltimeDeveloper : Developer
{
    public const decimal BaseSalary = 5_000_000m;
    public const decimal RatePerScorePoint = 20_000m;

    public FulltimeDeveloper(int id, string name, Project project, int featuresCompleted, int bugCount)
        : base(id, name, project, featuresCompleted, bugCount)
    {
    }

    public override string ContractStatus => "fulltime";

    public override double Score
    {
        get
        {
            double raw = 10.0 * FeaturesCompleted - 5.0 * BugCount;
            return Math.Max(0.0, raw);          // cannot be less than 0
        }
    }

    public override decimal TotalSalary
        => BaseSalary + (decimal)Score * RatePerScorePoint;
}
