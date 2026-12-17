namespace DeveloperPerformanceTracker;

public sealed record Project(int Id, string Name);

public sealed record Developer(int Id, string Name, int ProjectId, string ProjectName,
    string Contract, int Features, int Bugs)
{
    public int Score => Performance.Calculate(Contract, Features, Bugs);
}

public static class Performance
{
    public const string FullTime = "full time";
    public const string Freelance = "freelance";

    public static int Calculate(string contract, int features, int bugs)
    {
        ValidateCounts(features, bugs);
        return contract switch
        {
            FullTime => 10 * features - 5 * bugs,
            Freelance when features == 0 => 0,
            Freelance => (int)Math.Round(100.0 * (1.0 - 2.0 * bugs / (3.0 * features))),
            _ => throw new ArgumentException("Choose full time or freelance.")
        };
    }

    public static string ValidateName(string name)
    {
        name = name.Trim();
        if (name.Length is < 1 or > 120)
            throw new ArgumentException("Enter a name between 1 and 120 characters.");
        return name;
    }

    public static void ValidateCounts(int features, int bugs)
    {
        if (features is < 0 or > 1000000 || bugs is < 0 or > 1000000)
            throw new ArgumentException("Feature and bug counts must be between 0 and 1,000,000.");
    }
}
