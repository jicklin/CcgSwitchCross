namespace CcgSwitchCross.Models;

public enum SpeedTestStatus
{
    Idle,
    Testing,
    Success,
    Failed,
    Timeout
}

public class SpeedTestResult
{
    public Guid ConfigId { get; set; }
    public double? LatencyMs { get; set; }
    public SpeedTestStatus Status { get; set; } = SpeedTestStatus.Idle;
    public string? ErrorMessage { get; set; }
    public DateTime TestedAt { get; set; } = DateTime.UtcNow;

    public string LatencyDisplay => Status switch
    {
        SpeedTestStatus.Success when LatencyMs.HasValue => $"{LatencyMs.Value:F0}ms",
        SpeedTestStatus.Testing => "...",
        SpeedTestStatus.Failed => ErrorMessage ?? "Failed",
        SpeedTestStatus.Timeout => "Timeout",
        _ => ""
    };
}
