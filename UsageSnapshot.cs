namespace ChatGptUsageTray;

public sealed record UsageSnapshot(UsagePeriod Period, int Used, int Limit, DateTimeOffset UpdatedAt, DateTimeOffset? ResetAt = null, long? WindowMinutes = null, string? PlanType = null, string? LimitName = null, string? ModelName = null)
{
    public int Remaining => Math.Max(0, Limit - Used);
    public double Percent => Limit == 0 ? 0 : Math.Min(100, Used * 100d / Limit);
}
