using VoiceMemoApp;
using VoiceMemoApp.Models;
using VoiceMemoApp.Persistence;
using VoiceMemoApp.Services;
using VoiceMemoApp.Services.Audio;

var stateFile = Path.Combine(Directory.GetCurrentDirectory(), ".state", "recording-state.json");
var store = new FileRecordingStateStore(stateFile);
var caretaker = new RecordingCaretaker(store);
var app = new VoiceMemoApplication(caretaker);
var recorder = new FfmpegAudioRecorder();

Console.WriteLine("=== Voice Memo (Memento + SRP demo) ===");
Console.WriteLine("This menu lets you record, simulate a crash, recover, view history, or reset state.\n");

while (true)
{
    Console.WriteLine("Choose an option:");
    Console.WriteLine(" 1) Record (complete)");
    Console.WriteLine(" 2) Record (simulate crash before completion)");
    Console.WriteLine(" 3) Recover and finish recording");
    Console.WriteLine(" 4) View snapshot history");
    Console.WriteLine(" 5) Reset state (clear snapshots)");
    Console.WriteLine(" 6) Record REAL audio with microphone (ffmpeg)");
    Console.WriteLine(" 0) Exit");
    Console.Write("Selection: ");

    var choice = Console.ReadLine();
    Console.WriteLine();

    switch (choice)
    {
        case "1":
            RunRecording(app, caretaker, crashBeforeComplete: false);
            break;
        case "2":
            RunRecording(app, caretaker, crashBeforeComplete: true);
            break;
        case "3":
            RunRecording(app, caretaker, crashBeforeComplete: false, recoveryOnly: true);
            break;
        case "4":
            ShowHistory(caretaker);
            break;
        case "5":
            ResetState(store);
            break;
        case "6":
            RecordRealAudio(recorder, caretaker);
            break;
        case "0":
            return;
        default:
            Console.WriteLine("Invalid choice. Try again.\n");
            break;
    }

    Console.WriteLine();
}

static void RunRecording(VoiceMemoApplication app, RecordingCaretaker caretaker, bool crashBeforeComplete, bool recoveryOnly = false)
{
    var recording = app.StartOrRecover("Team Sync Memo", "recordings/team-sync.wav");

    Console.WriteLine($"Recording ID: {recording.RecordingId}");
    Console.WriteLine($"Title: {recording.Title}");
    Console.WriteLine($"File: {recording.FilePath}");

    if (recording.Status != RecordingStatus.Completed && recording.DurationSeconds > 0)
    {
        Console.WriteLine($"Recovered from previous run -> Duration: {recording.DurationSeconds}s, Status: {recording.Status}");
    }

    if (recoveryOnly && recording.Status == RecordingStatus.Completed)
    {
        Console.WriteLine("Nothing to recover; already completed.");
        return;
    }

    var snapshots = app.SimulateRecording(recording, new[] { 5, 10, 15 }, crashBeforeComplete);

    Console.WriteLine("\nSnapshots saved (persisted to .state/recording-state.json):");
    foreach (var snap in snapshots)
    {
        var fileState = File.Exists(snap.FilePath) ? "file✔" : "file✘";
        var outcome = snap.Status is RecordingStatus.Completed ? "finished" : snap.Status is RecordingStatus.Interrupted or RecordingStatus.Failed ? "aborted" : "ongoing";
        var name = Path.GetFileName(snap.FilePath);
        Console.WriteLine($"- {snap.SavedAt:HH:mm:ss} | {snap.Status,-11} | {outcome,-8} | {snap.Mode,-9} | {snap.DurationSeconds,3}s | {fileState} | {name} | {snap.Note}");
    }

    var latest = caretaker.GetLatest();
    Console.WriteLine($"\nLatest persisted status: {latest?.Status} at {latest?.DurationSeconds}s");

    if (crashBeforeComplete)
    {
        Console.WriteLine("Simulated crash BEFORE completion. Choose option 3 to recover and finish.");
    }
    else if (recording.Status == RecordingStatus.Completed)
    {
        Console.WriteLine("Recording completed. Use option 2 to simulate an interruption, or 5 to reset state.");
    }
    else
    {
        Console.WriteLine("Rerun or recover to finish.");
    }
}

static void ShowHistory(RecordingCaretaker caretaker)
{
    var history = caretaker.GetHistory();
    if (history.Count == 0)
    {
        Console.WriteLine("No snapshots saved yet.");
        return;
    }

    Console.WriteLine("Snapshot history:");
    foreach (var snap in history)
    {
        var fileState = File.Exists(snap.FilePath) ? "file✔" : "file✘";
        var outcome = snap.Status is RecordingStatus.Completed ? "finished" : snap.Status is RecordingStatus.Interrupted or RecordingStatus.Failed ? "aborted" : "ongoing";
        var name = Path.GetFileName(snap.FilePath);
        Console.WriteLine($"- {snap.SavedAt:yyyy-MM-dd HH:mm:ss} | {snap.Status,-11} | {outcome,-8} | {snap.Mode,-9} | {snap.DurationSeconds,3}s | {fileState} | {name} | {snap.Note}");
    }
}

static void ResetState(IRecordingStateStore store)
{
    store.Clear();
    Console.WriteLine("State cleared. You can record from scratch now.");
}

static void RecordRealAudio(FfmpegAudioRecorder recorder, RecordingCaretaker caretaker)
{
    if (!recorder.IsAvailable)
    {
        Console.WriteLine("ffmpeg not found. Please install ffmpeg and ensure it's on PATH.");
        return;
    }

    Console.Write("Enter a title (default: Voice Memo): ");
    var titleInput = Console.ReadLine();
    var title = string.IsNullOrWhiteSpace(titleInput) ? "Voice Memo" : titleInput.Trim();

    Console.Write("Duration seconds (default 10): ");
    var durationInput = Console.ReadLine();
    var durationSeconds = 10;
    if (!string.IsNullOrWhiteSpace(durationInput) && int.TryParse(durationInput, out var parsed) && parsed > 0)
    {
        durationSeconds = parsed;
    }

    var recordingsDir = Path.Combine(Directory.GetCurrentDirectory(), "recordings");
    Directory.CreateDirectory(recordingsDir);
    var outputPath = Path.Combine(recordingsDir, $"{SanitizeFileName(title)}-{DateTime.UtcNow:yyyyMMdd-HHmmss}.wav");

    var recording = Recording.CreateNew(title, outputPath, RecordingMode.Real);

    recording.Advance(durationSeconds, "Starting real capture");
    caretaker.Backup(recording);

    Console.WriteLine($"Recording {durationSeconds}s of audio to: {outputPath}");
    Console.WriteLine("Press Ctrl+C to abort.");

    if (!recorder.Record(TimeSpan.FromSeconds(durationSeconds), outputPath, out var error))
    {
        recording.MarkFailed(error ?? "Recording failed");
        caretaker.Backup(recording);
        Console.WriteLine($"Recording failed: {error}");
        return;
    }

    recording.MarkSaving("Persisting audio to disk");
    caretaker.Backup(recording);

    recording.MarkCompleted("Saved successfully");
    caretaker.Backup(recording);

    Console.WriteLine("Recording finished and saved.");
}

static string SanitizeFileName(string name)
{
    foreach (var c in Path.GetInvalidFileNameChars())
    {
        name = name.Replace(c, '_');
    }
    return name.Length == 0 ? "memo" : name;
}
