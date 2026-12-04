namespace MT.Milestones;

public static class MilestonesDbProperties
{
    public static string DbTablePrefix { get; set; } = "Milestones";

    public static string? DbSchema { get; set; } = null;

    public const string ConnectionStringName = "Milestones";
}
