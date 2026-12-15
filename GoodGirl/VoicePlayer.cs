using NAudio.Wave;
using Dalamud.Plugin.Services;
using System;
using System.IO;

namespace GoodGirl;

public sealed class VoicePlayer : IDisposable
{
    private readonly IPluginLog log;
    private WaveOutEvent? outputDevice;
    private AudioFileReader? audioFile;
    public float Volume { get; set; } = 1.0f;

    public VoicePlayer(IPluginLog log)
    {
        this.log = log;
    }

    public void Play(string filePath)
    {
        Stop();

        try
        {
            var newAudioFile = new AudioFileReader(filePath);
            audioFile = newAudioFile;
            newAudioFile.Volume = Math.Clamp(Volume, 0f, 2f);

            var newOutputDevice = new WaveOutEvent();
            outputDevice = newOutputDevice;

            newOutputDevice.PlaybackStopped += (_, _) =>
            {
                //only clean up playback if it's the current one
                if (outputDevice != newOutputDevice) { return; }
                outputDevice = null;
                audioFile = null;

                newOutputDevice.Dispose();
                newAudioFile.Dispose();
            };

            newOutputDevice.Init(newAudioFile);
            newOutputDevice.Play();

            log.Information($"GG: Playing {Path.GetFileName(filePath)}");
        } 
        catch (Exception e)
        {
            log.Error($"GG: Audio playback failed: {e.Message}");         
            Stop();   
        }
    }

    public void Stop()
    {
        var oldOutput = outputDevice;
        var oldAudio = audioFile;

        outputDevice = null;
        audioFile = null;

        if (oldOutput != null)
        {
            oldOutput.Stop();
            oldOutput.Dispose();
        }

        oldAudio?.Dispose();
    }
    public void Dispose() { Stop(); }

    public void OnPlaybackStopped(object? sender, StoppedEventArgs e) { Stop(); }
}