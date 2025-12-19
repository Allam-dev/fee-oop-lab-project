using System.Text.Json;
using System.Text.Json.Serialization;
using VoiceMemoApp.Models;

namespace VoiceMemoApp.Persistence;

public sealed class FileRecordingStateStore : IRecordingStateStore
{
    private readonly string _filePath;
    private readonly JsonSerializerOptions _serializerOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public FileRecordingStateStore(string filePath)
    {
        _filePath = filePath;
    }

    public void Save(RecordingState state)
    {
        EnsureDirectory();

        var history = LoadAllInternal();
        history.Add(state);

        var json = JsonSerializer.Serialize(history, _serializerOptions);
        var tempFile = _filePath + ".tmp";
        File.WriteAllText(tempFile, json);
        File.Move(tempFile, _filePath, overwrite: true);
    }

    public IReadOnlyList<RecordingState> LoadAll()
    {
        return LoadAllInternal();
    }

    public RecordingState? LoadLatest()
    {
        var all = LoadAllInternal();
        return all.Count == 0 ? null : all[^1];
    }

    public void Clear()
    {
        if (File.Exists(_filePath))
        {
            File.Delete(_filePath);
        }
    }

    private List<RecordingState> LoadAllInternal()
    {
        if (!File.Exists(_filePath))
        {
            return new List<RecordingState>();
        }

        try
        {
            var json = File.ReadAllText(_filePath);
            var data = JsonSerializer.Deserialize<List<RecordingState>>(json, _serializerOptions);
            return data ?? new List<RecordingState>();
        }
        catch
        {
            // Corrupted file: move aside and start fresh to avoid blocking recovery.
            var corruptPath = _filePath + ".corrupt";
            try
            {
                File.Move(_filePath, corruptPath, overwrite: true);
            }
            catch
            {
                // best effort
            }

            return new List<RecordingState>();
        }
    }

    private void EnsureDirectory()
    {
        var directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrWhiteSpace(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }
    }
}
