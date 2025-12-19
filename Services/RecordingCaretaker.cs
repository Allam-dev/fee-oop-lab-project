using VoiceMemoApp.Models;
using VoiceMemoApp.Persistence;

namespace VoiceMemoApp.Services;

/// <summary>
/// Caretaker in the Memento pattern. Persists and fetches recording snapshots via a storage abstraction.
/// </summary>
public sealed class RecordingCaretaker
{
    private readonly IRecordingStateStore _store;

    public RecordingCaretaker(IRecordingStateStore store)
    {
        _store = store;
    }

    public RecordingState Backup(Recording recording)
    {
        var snapshot = recording.CreateSnapshot();
        _store.Save(snapshot);
        return snapshot;
    }

    public RecordingState? GetLatest() => _store.LoadLatest();

    public IReadOnlyList<RecordingState> GetHistory() => _store.LoadAll();
}
