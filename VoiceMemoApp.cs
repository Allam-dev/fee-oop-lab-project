using VoiceMemoApp.Models;
using VoiceMemoApp.Services;

namespace VoiceMemoApp;

public sealed class VoiceMemoApplication
{
    private readonly RecordingCaretaker _caretaker;

    public VoiceMemoApplication(RecordingCaretaker caretaker)
    {
        _caretaker = caretaker;
    }

    public Recording StartOrRecover(string title, string filePath, RecordingMode mode = RecordingMode.Simulated)
    {
        var existing = _caretaker.GetLatest();
        if (existing is not null && existing.Status != RecordingStatus.Completed)
        {
            var recording = Recording.CreateNew(title, filePath, existing.Mode);
            recording.Restore(existing);
            return recording;
        }

        return Recording.CreateNew(title, filePath, mode);
    }

    public IEnumerable<RecordingState> SimulateRecording(Recording recording, IEnumerable<int> checkpointsSeconds, bool crashBeforeComplete = false)
    {
        var snapshots = new List<RecordingState>();

        foreach (var targetSeconds in checkpointsSeconds.OrderBy(s => s))
        {
            if (targetSeconds <= recording.DurationSeconds)
            {
                continue; // already recorded this far
            }

            var additional = targetSeconds - recording.DurationSeconds;
            recording.Advance(additional, $"Progress reached {recording.DurationSeconds}s");
            snapshots.Add(_caretaker.Backup(recording));
        }

        if (crashBeforeComplete)
        {
            recording.MarkInterrupted("Simulated crash before completion");
            snapshots.Add(_caretaker.Backup(recording));
            return snapshots; // simulate crash before completion
        }

        recording.MarkSaving("Persisting audio to disk");
        snapshots.Add(_caretaker.Backup(recording));

        recording.MarkCompleted("Saved successfully");
        snapshots.Add(_caretaker.Backup(recording));

        return snapshots;
    }
}
