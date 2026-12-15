using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;

namespace GoodGirl.Windows;

public class ConfigWindow : Window, IDisposable
{
    private readonly Configuration configuration;

    public ConfigWindow(Plugin plugin) : base("Good Girl - Settings")
    {
        Flags = ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoCollapse;

        Size = new Vector2(320, 140);
        SizeCondition = ImGuiCond.FirstUseEver;

        configuration = plugin.Configuration;
    }

    public void Dispose() { }

    public override void Draw()
    {
        //Volume slider
        float volumePercent = configuration.Volume * 100f;

        if (ImGui.SliderFloat(
            "Volume",
            ref volumePercent,
            0f,
            100f,
            "%.0f%%"))
        {
            configuration.Volume = volumePercent / 100f;
            configuration.Save();
        }

        //Interval slider
        int interval = configuration.IntervalSeconds;

        if (ImGui.SliderInt(
            "Voice Interval (Seconds)",
            ref interval,
            10,
            120))
        {
            configuration.IntervalSeconds = interval;
            configuration.Save();
        }

        ImGui.Spacing();
        ImGui.Text($"Current interval: {configuration.IntervalSeconds} seconds");
    }
}
