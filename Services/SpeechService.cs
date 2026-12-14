// Copyright (c) 2026 LanDen Labs - Dennis Lang
using System.Diagnostics;
using Windows.Media.Core;
using Windows.Media.Playback;
using Windows.Media.SpeechSynthesis;

namespace WinWidgetPerf.Services;

/// <summary>
/// Speaks short phrases through the WinRT (OneCore) speech synthesizer. A new phrase
/// cuts off whatever is still playing, and the same phrase for the same element is not
/// repeated within <see cref="RepeatWindow"/> so jittery hovering doesn't stutter.
/// </summary>
public static class SpeechService
{
    private static readonly TimeSpan RepeatWindow = TimeSpan.FromSeconds(1.5);

    private static SpeechSynthesizer? _synth;
    private static MediaPlayer? _player;
    private static bool _unavailable;
    private static string? _lastKey;
    private static DateTime _lastSpoken;
    private static int _generation;   // drops stale results when a newer phrase was requested mid-synthesis

    /// <summary>Speaks <paramref name="text"/>; <paramref name="key"/> identifies the hovered element.</summary>
    public static async void Speak(string key, string text)
    {
        if (_unavailable || string.IsNullOrWhiteSpace(text)) return;

        var now = DateTime.UtcNow;
        if (key == _lastKey && now - _lastSpoken < RepeatWindow) return;
        _lastKey = key;
        _lastSpoken = now;

        int gen = ++_generation;
        try
        {
            _synth ??= new SpeechSynthesizer();
            _player ??= new MediaPlayer { AutoPlay = false };

            var stream = await _synth.SynthesizeTextToStreamAsync(text);
            if (gen != _generation) { stream.Dispose(); return; }

            _player.Pause();
            _player.Source = MediaSource.CreateFromStream(stream, stream.ContentType);
            _player.Play();
        }
        catch (Exception ex)
        {
            // No voices installed / audio service unavailable — stop trying for this session.
            Debug.WriteLine($"SpeechService: {ex.Message}");
            _unavailable = true;
        }
    }

    /// <summary>Stops any phrase currently playing.</summary>
    public static void Stop()
    {
        ++_generation;
        try { _player?.Pause(); } catch { }
    }
}
