# Voice Memo App (Memento + SRP)

Purpose: demonstrate crash-safe state persistence with the Memento pattern for both simulated and real microphone recordings (via ffmpeg). The code is intentionally small and explicit so the role of each class is clear.

## Design patterns & principles
**Memento pattern** 🎛️
- Originator — `Recording`: owns mutable state; creates/restores snapshots.
- Memento — `RecordingState`: immutable snapshot (status, mode, duration, file path, note, timestamp).
- Caretaker — `RecordingCaretaker`: saves/loads snapshots through a store.
- Store — `IRecordingStateStore` + `FileRecordingStateStore`: persistence mechanism kept outside the originator.

**Single Responsibility Principle (SRP)** 📑
- `Recording`: state + transitions only (no I/O, no UI).
- `RecordingState`: snapshot data only.
- `RecordingCaretaker`: snapshot coordination only.
- `FileRecordingStateStore`: persistence only.
- `VoiceMemoApplication`: orchestration of flows (start/recover/simulate/finish) only.
- `Program`: UI/menu and wiring only.
- `FfmpegAudioRecorder`: audio capture only.

**Supporting ideas**
- Interface-based decoupling: `IRecordingStateStore` allows swapping persistence (e.g., DB) without touching recording logic.
- Fail-safe writes: temp-file then atomic move to reduce corruption risk.
- Separation of concerns: UI, orchestration, state management, persistence, and audio capture remain isolated.

## Quick start
```bash
cd /home/allam/Desktop/oop-lab-project
dotnet run
```
Interactive menu:
- `1` Record (complete)
- `2` Record with simulated crash (marks `Interrupted`)
- `3` Recover and finish recording
- `4` View snapshot history
- `5` Reset state (clear snapshots)
- `6` Record REAL audio with microphone (ffmpeg)
- `0` Exit

Snapshot format: `Status | Outcome | Mode | Duration | file✔/file✘ | FileName | Note`
- Outcome: `finished` (completed), `aborted` (interrupted/failed), `ongoing` (in-flight)
- Status: `Recording`, `Saving`, `Completed`, `Interrupted`, `Failed`

## What each file does (what / where / why)
- `Program.cs` — CLI menu and wiring; prints snapshots so you can see state, outcome, mode, file presence, and notes.
- `VoiceMemoApp.cs` — Orchestrator; starts or recovers recordings, simulates checkpoints, handles crash simulation (`Interrupted`).
- `Models/Recording.cs` — Originator; owns mutable recording state, marks statuses, produces/restores snapshots.
- `Models/RecordingState.cs` — Memento; immutable snapshot (status, mode, duration, file path, note, timestamp).
- `Services/RecordingCaretaker.cs` — Caretaker; persists and retrieves snapshots via the store.
- `Persistence/IRecordingStateStore.cs` — Abstraction for saving/loading/clearing snapshots.
- `Persistence/FileRecordingStateStore.cs` — JSON store with temp-file writes to avoid corruption.
- `Services/Audio/FfmpegAudioRecorder.cs` — Optional mic capture to WAV using ffmpeg.

## Flow (stepwise)
1) Menu choice (`Program.cs`).
2) Start or recover (`VoiceMemoApp.StartOrRecover`): if latest snapshot isn’t `Completed`, restore; else start fresh.
3) Simulated recording (`VoiceMemoApp.SimulateRecording`): advance checkpoints; optional crash marks `Interrupted` and stops.
4) Real recording (`RecordRealAudio` + `FfmpegAudioRecorder`): capture WAV; mark `Saving`, then `Completed` or `Failed`; snapshots note file existence.
5) History view (`ShowHistory`): prints `Status | Outcome | Mode | Duration | file✔/file✘ | FileName | Note` to reveal finished vs aborted runs.

## Requirements
- .NET SDK 10.0+
- (Optional) `ffmpeg` on PATH for real recording (default input: PulseAudio `-f pulse -i default`; adjust in `FfmpegAudioRecorder` if needed).

## Demo recipes
- Simulate crash & recover: choose `2` (ends `Interrupted`), then `3` to resume and finish.
- Real recording: choose `6`, enter title & duration; output to `recordings/<title>-<timestamp>.wav` with mode `Real` in snapshots.
- Clean slate: choose `5` or delete `.state/recording-state.json` and `recordings/`.

## Data locations
- Snapshots: `.state/recording-state.json`
- Audio: `recordings/*.wav`

## Troubleshooting
- `ffmpeg not found`: install via your distro and ensure PATH.
- Mic/input issues: adjust ffmpeg input args in `FfmpegAudioRecorder`.
- Corrupt state file: delete `.state/recording-state.json` (writes are temp-then-move to minimize this).