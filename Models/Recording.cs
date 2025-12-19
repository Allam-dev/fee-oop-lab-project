namespace VoiceMemoApp.Models;

/// <summary>
/// Originator in the Memento pattern. Holds the mutable recording state and can produce/restore snapshots.
/// </summary>
public sealed class Recording
{
    public Guid RecordingId { get; private set; }

    public string Title { get; private set; } = string.Empty;

    public string FilePath { get; private set; } = string.Empty;

    public int DurationSeconds { get; private set; }

    public RecordingStatus Status { get; private set; } = RecordingStatus.Idle;

    public string? Note { get; private set; }

    public RecordingMode Mode { get; private set; } = RecordingMode.Simulated;

    private Recording()
    {
    }

    public static Recording CreateNew(string title, string filePath, RecordingMode mode = RecordingMode.Simulated)
    {
        return new Recording
        {
            RecordingId = Guid.NewGuid(),
            Title = title,
            FilePath = filePath,
            Mode = mode,
            Status = RecordingStatus.Idle,
            DurationSeconds = 0
        };
    }

    public void Advance(int additionalSeconds, string? note = null)
    {
        if (additionalSeconds < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(additionalSeconds), "Must be non-negative.");
        }

        DurationSeconds += additionalSeconds;
        Status = RecordingStatus.Recording;
        Note = note;
    }

    public void MarkSaving(string? note = null)
    {
        Status = RecordingStatus.Saving;
        Note = note;
    }

    public void MarkCompleted(string? note = null)
    {
        Status = RecordingStatus.Completed;
        Note = note;
    }

    public void MarkFailed(string note)
    {
        Status = RecordingStatus.Failed;
        Note = note;
    }

    public void MarkInterrupted(string? note = null)
    {
        Status = RecordingStatus.Interrupted;
        Note = note;
    }

    public RecordingState CreateSnapshot()
    {
        return new RecordingState
        {
            RecordingId = RecordingId,
            Title = Title,
            FilePath = FilePath,
            DurationSeconds = DurationSeconds,
            Status = Status,
            Mode = Mode,
            SavedAt = DateTimeOffset.UtcNow,
            Note = Note
        };
    }

    public void Restore(RecordingState state)
    {
        RecordingId = state.RecordingId;
        Title = state.Title;
        FilePath = state.FilePath;
        DurationSeconds = state.DurationSeconds;
        Status = state.Status;
        Mode = state.Mode;
        Note = state.Note;
    }
}
