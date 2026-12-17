namespace DevTeamPerformanceTracker.Models;

/// <summary>
/// Inheritance: a freelance employee. No base salary.
///
/// Score  = 100 * (1 - (2 * Bugs) / (3 * Features))     (clamped at 0, may exceed 100)
/// Salary = Features * rate, where rate depends on the score band:
///          Score >= 80            -> Rp500,000 * Features
///          50 <= Score < 80       -> Rp400,000 * Features
///          Score < 50             -> Rp250,000 * Features
/// </summary>
public sealed class FreelanceDeveloper : Developer
{
    public FreelanceDeveloper(int id, string name, Project project, int featuresCompleted, int bugCount)
        : base(id, name, project, featuresCompleted, bugCount)
    {
    }

    public override string ContractStatus => "freelance";

    public override double Score
    {
        get
        {
            // Avoid division by zero when no features are completed.
            if (FeaturesCompleted == 0)
                return 0.0;

            double raw = 100.0 * (1.0 - (2.0 * BugCount) / (3.0 * FeaturesCompleted));
            return Math.Max(0.0, raw);          // cannot be less than 0
        }
    }

    public override decimal TotalSalary
    {
        get
        {
            decimal rate =
                Score >= 80 ? 500_000m :
                Score >= 50 ? 400_000m :
                              250_000m;
            return rate * FeaturesCompleted;
        }
    }
}
