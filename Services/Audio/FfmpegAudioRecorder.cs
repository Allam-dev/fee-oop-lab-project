using System.Diagnostics;

namespace VoiceMemoApp.Services.Audio;

/// <summary>
/// Thin wrapper around ffmpeg to capture microphone audio to a WAV file.
/// Requires ffmpeg to be installed and available on PATH.
/// </summary>
public sealed class FfmpegAudioRecorder
{
    private readonly string? _ffmpegPath;

    public FfmpegAudioRecorder(string? ffmpegPath = null)
    {
        _ffmpegPath = ffmpegPath ?? FindOnPath("ffmpeg");
    }

    public bool IsAvailable => _ffmpegPath is not null;

    /// <summary>
    /// Records audio for the given duration into the target WAV path.
    /// Returns true on success, otherwise false with an error message.
    /// </summary>
    public bool Record(TimeSpan duration, string outputPath, out string? error)
    {
        error = null;

        if (!IsAvailable)
        {
            error = "ffmpeg not found. Please install ffmpeg and ensure it's on PATH.";
            return false;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);

        using var process = new Process();
        process.StartInfo = BuildStartInfo(duration, outputPath);

        try
        {
            process.Start();
        }
        catch (Exception ex)
        {
            error = $"Failed to start ffmpeg: {ex.Message}";
            return false;
        }

        var stderr = new List<string>();
        process.ErrorDataReceived += (_, e) => { if (e.Data is not null) stderr.Add(e.Data); };
        process.BeginErrorReadLine();

        process.WaitForExit();

        if (process.ExitCode != 0)
        {
            error = stderr.Count == 0 ? "ffmpeg exited with non-zero code." : string.Join('\n', stderr);
            return false;
        }

        return File.Exists(outputPath);
    }

    private ProcessStartInfo BuildStartInfo(TimeSpan duration, string outputPath)
    {
        // Using PulseAudio input on Linux by default. Users can edit to match their system if needed.
        var info = new ProcessStartInfo
        {
            FileName = _ffmpegPath!,
            RedirectStandardError = true,
            RedirectStandardOutput = false,
            RedirectStandardInput = false,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        info.ArgumentList.Add("-y");
        info.ArgumentList.Add("-f");
        info.ArgumentList.Add("pulse");
        info.ArgumentList.Add("-i");
        info.ArgumentList.Add("default");
        info.ArgumentList.Add("-t");
        info.ArgumentList.Add(((int)Math.Ceiling(duration.TotalSeconds)).ToString());
        info.ArgumentList.Add(outputPath);

        return info;
    }

    private static string? FindOnPath(string exe)
    {
        // Simple PATH search. Works cross-platform for executable name.
        var paths = (Environment.GetEnvironmentVariable("PATH") ?? string.Empty)
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries);

        foreach (var path in paths)
        {
            var candidate = Path.Combine(path, exe);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            // Windows extension fallback
            var candidateExe = candidate + ".exe";
            if (File.Exists(candidateExe))
            {
                return candidateExe;
            }
        }

        return null;
    }
}
