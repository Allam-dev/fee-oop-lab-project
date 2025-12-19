using VoiceMemoApp.Models;

namespace VoiceMemoApp.Persistence;

public interface IRecordingStateStore
{
    void Save(RecordingState state);

    IReadOnlyList<RecordingState> LoadAll();

    RecordingState? LoadLatest();

    void Clear();
}
