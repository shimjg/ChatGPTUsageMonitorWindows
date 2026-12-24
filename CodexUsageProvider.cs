using System.Diagnostics;
using System.IO;
using System.Text.Json;

namespace ChatGptUsageTray;

public sealed class CodexUsageProvider : IUsageProvider, IDisposable
{
    private Process? _server;
    private int _requestId;
    private readonly SemaphoreSlim _gate = new(1, 1);

    public async Task<UsageSnapshot> GetAsync(UsagePeriod period, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            EnsureServer();
            await SendAsync("initialize", new { clientInfo = new { name = "codex-gauge", title = "Codex Gauge", version = "1.0" } }, cancellationToken);
            await SendNotificationAsync("initialized", new { }, cancellationToken);
            using var response = await SendAsync("account/rateLimits/read", new { }, cancellationToken);
            return ParseSnapshot(response, period);
        }
        finally { _gate.Release(); }
    }

    private void EnsureServer()
    {
        if (_server is { HasExited: false }) return;
        _server = new Process { StartInfo = new ProcessStartInfo("cmd.exe", "/d /c codex app-server --stdio") { RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true } };
        _server.Start();
    }

    private async Task<JsonDocument> SendAsync(string method, object parameters, CancellationToken ct)
    {
        var id = Interlocked.Increment(ref _requestId);
        await _server!.StandardInput.WriteLineAsync(JsonSerializer.Serialize(new { id, method, @params = parameters }));
        await _server.StandardInput.FlushAsync(ct);
        while (true)
        {
            var line = await _server.StandardOutput.ReadLineAsync(ct) ?? throw new IOException("Codex app-server 연결이 종료되었습니다.");
            using var candidate = JsonDocument.Parse(line);
            if (candidate.RootElement.TryGetProperty("id", out var responseId) && responseId.GetInt32() == id) return JsonDocument.Parse(line);
        }
    }

    private async Task SendNotificationAsync(string method, object parameters, CancellationToken ct)
    {
        await _server!.StandardInput.WriteLineAsync(JsonSerializer.Serialize(new { method, @params = parameters }));
        await _server.StandardInput.FlushAsync(ct);
    }

    private static UsageSnapshot ParseSnapshot(JsonDocument document, UsagePeriod period)
    {
        var root = document.RootElement;
        var snapshot = root.TryGetProperty("result", out var result) ? result : root;
        var limits = snapshot.TryGetProperty("rateLimits", out var direct) ? direct : snapshot;
        var windowName = period == UsagePeriod.OneWeek ? "secondary" : "primary";
        if (!limits.TryGetProperty(windowName, out var node) || node.ValueKind != JsonValueKind.Object)
            throw new InvalidDataException("Codex rate-limit 응답에 해당 제한 구간이 없습니다.");
        var used = node.TryGetProperty("usedPercent", out var usedProp) ? usedProp.GetInt32() : throw new InvalidDataException("사용량 값이 없습니다.");
        DateTimeOffset? resetAt = null;
        if (node.TryGetProperty("resetsAt", out var reset) && reset.ValueKind == JsonValueKind.Number && reset.TryGetInt64(out var epoch)) resetAt = DateTimeOffset.FromUnixTimeSeconds(epoch).ToLocalTime();
        long? minutes = node.TryGetProperty("windowDurationMins", out var duration) && duration.ValueKind == JsonValueKind.Number ? duration.GetInt64() : null;
        var plan = limits.TryGetProperty("planType", out var planProp) ? planProp.GetString() : null;
        var limitName = limits.TryGetProperty("limitName", out var nameProp) ? nameProp.GetString() : null;
        var model = limits.TryGetProperty("normalModelSlug", out var modelProp) ? modelProp.GetString() : null;
        return new UsageSnapshot(period, Math.Clamp(used, 0, 100), 100, DateTimeOffset.Now, resetAt, minutes, plan, limitName, model);
    }

    public void Dispose() { try { if (_server is { HasExited: false }) _server.Kill(true); } catch { } _server?.Dispose(); _gate.Dispose(); }
}
