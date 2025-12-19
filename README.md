# Voice Memo App (Memento + SRP)

Goal: show how crash-safe state persistence works with the Memento pattern, both for simulated runs and real microphone recordings via ffmpeg. Everything is small, explicit, and documented so you know what/where/why each piece exists.

## Quick start (run it)
```bash
cd /home/allam/Desktop/oop-lab-project
dotnet run
```
You’ll get an interactive menu:
- `1` Record (complete)
- `2` Record with simulated crash (stops before completion, marks `Interrupted`)
- `3` Recover and finish recording
- `4` View snapshot history
- `5` Reset state (clear snapshots)
- `6` Record REAL audio with microphone (ffmpeg)
- `0` Exit

Snapshot line format: `Status | Outcome | Mode | Duration | file✔/file✘ | FileName | Note`
- Outcome: `finished` (completed), `aborted` (interrupted/failed), `ongoing` (in-flight)
- Status: `Recording`, `Saving`, `Completed`, `Interrupted`, `Failed`

## What each file does (what/where/why)
- `Program.cs` — CLI menu + wiring. Shows snapshots/history so you can see state, outcome, mode, file existence, and notes.
- `VoiceMemoApp.cs` — Orchestrator. Starts or recovers recordings, simulates checkpoints, and handles crash simulation (`Interrupted`).
- `Models/Recording.cs` — Originator. Holds mutable state; can mark statuses, produce snapshots, and restore from them.
- `Models/RecordingState.cs` — Memento. Immutable snapshot (Status, Outcome via Status, Mode, Duration, FilePath, Note, SavedAt).
- `Services/RecordingCaretaker.cs` — Caretaker. Persists and retrieves snapshots via the store.
- `Persistence/IRecordingStateStore.cs` — Abstraction for saving/loading/clearing snapshots.
- `Persistence/FileRecordingStateStore.cs` — JSON store with temp-file writes to avoid corruption.
- `Services/Audio/FfmpegAudioRecorder.cs` — Optional real mic capture to WAV using ffmpeg.

## How it flows (step-by-step)
1) **Menu selection** (`Program.cs`): you pick record/recover/history/reset/real-record.
2) **Start or recover** (`VoiceMemoApp.StartOrRecover`): if the last snapshot isn’t `Completed`, we restore it; otherwise we start fresh.
3) **Simulated recording** (`VoiceMemoApp.SimulateRecording`): advances checkpoints, saves snapshots; optional crash sets `Interrupted` and stops.
4) **Real recording** (`RecordRealAudio` in `Program.cs` + `FfmpegAudioRecorder`): captures WAV, marks `Saving`, then `Completed` or `Failed` on error; snapshots track the file path and whether the file exists.
5) **History view** (`ShowHistory` in `Program.cs`): prints `Status | Outcome | Mode | Duration | file✔/file✘ | FileName | Note` so you can tell if a run finished, aborted, or is missing files.

## Requirements
- .NET SDK 10.0+
- (Optional) `ffmpeg` on PATH for real recording. Default input uses PulseAudio (`-f pulse -i default`); tweak in `FfmpegAudioRecorder` if your input differs.

## Demo recipes
- **Simulate crash & recover:** choose `2` (ends `Interrupted`), then `3` to resume and finish.
- **Real recording:** choose `6`, enter title & duration. Output: `recordings/<title>-<timestamp>.wav` plus snapshots showing mode `Real` and file presence.
- **Clean slate:** choose `5` or delete `.state/recording-state.json` and `recordings/`.

## Data locations
- Snapshots: `.state/recording-state.json`
- Audio: `recordings/*.wav`

## Troubleshooting (why things fail & what to check)
- `ffmpeg not found`: install via your distro (`sudo apt install ffmpeg`, etc.) and ensure it’s on PATH.
- Mic/input issues: adjust the ffmpeg input args in `FfmpegAudioRecorder` to match your device.
- Corrupt state file: the store writes via temp file; if corruption happens, delete `.state/recording-state.json` and rerun.