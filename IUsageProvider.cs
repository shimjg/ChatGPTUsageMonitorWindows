namespace ChatGptUsageTray;

public interface IUsageProvider
{
    Task<UsageSnapshot> GetAsync(UsagePeriod period, CancellationToken cancellationToken = default);
}

// 공식 사용량 API가 제공되지 않는 환경에서도 UI를 먼저 검증하기 위한 임시 공급자입니다.
public sealed class DemoUsageProvider : IUsageProvider
{
    public Task<UsageSnapshot> GetAsync(UsagePeriod period, CancellationToken cancellationToken = default)
    {
        var (used, limit) = period switch
        {
            UsagePeriod.FiveHours => (18, 40),
            UsagePeriod.OneDay => (63, 160),
            _ => (210, 800)
        };
        return Task.FromResult(new UsageSnapshot(period, used, limit, DateTimeOffset.Now));
    }
}
