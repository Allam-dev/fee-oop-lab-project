namespace VoiceMemoApp.Models;

public enum RecordingStatus
{
    Idle,
    Recording,
    Saving,
    Completed,
    Failed,
    Interrupted
}

public enum RecordingMode
{
    Simulated,
    Real
}

/// <summary>
/// Memento capturing a recording snapshot that can be persisted and restored.
/// </summary>
public sealed class RecordingState
{
    public required Guid RecordingId { get; init; }

    public required string Title { get; init; }

    public required string FilePath { get; init; }

    public int DurationSeconds { get; init; }

    public RecordingStatus Status { get; init; }

    public RecordingMode Mode { get; init; } = RecordingMode.Simulated;

    public DateTimeOffset SavedAt { get; init; }

    public string? Note { get; init; }
}
