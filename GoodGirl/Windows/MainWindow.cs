using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;

namespace GoodGirl.Windows;

public class MainWindow : Window, IDisposable
{
    private readonly Plugin plugin;
    private static readonly Vector4 Pink = new(1.0f, 0.40f, 0.68f, 1.0f);

    // We give this window a hidden ID using ##.
    // The user will see "My Amazing Window" as window title,
    // but for ImGui the ID is "My Amazing Window##With a hidden ID"
    public MainWindow(Plugin plugin, string goatImagePath)
        : base("Good Girl###GoodGirlMain")
    {
        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(350, 180),
            MaximumSize = new Vector2(float.MaxValue, float.MaxValue)
        };

        SizeCondition = ImGuiCond.FirstUseEver;

        this.plugin = plugin;
    }

    public void Dispose() { }

    public override void Draw()
    {
        ImGui.SetWindowFontScale(1.5f);
        ImGui.TextColored(Pink, "Good Girl Settings");
        ImGui.SetWindowFontScale(1.0f);

        ImGui.Separator();
        ImGui.Spacing();
        ImGui.Separator();

        ImGui.SetWindowFontScale(1.2F);
        ImGui.Text("Volume Slider");
        ImGui.SetWindowFontScale(1.0F);

        float volume = plugin.Configuration.Volume * 100f;
        if(ImGui.SliderFloat(
            "%",
            ref volume,
            0f,
            100f,
            "%.0f%%"))
        {
            plugin.Configuration.Volume =  volume / 100f;
            plugin.Configuration.Save();
        }

        ImGui.Spacing();
        ImGui.Spacing();

        ImGui.SetWindowFontScale(1.2F);
        ImGui.Text("Interval");
        ImGui.SetWindowFontScale(1.0F);

        int interval = plugin.Configuration.IntervalSeconds;
        if(ImGui.SliderInt(
            "seconds",
            ref interval,
            10,
            120,
            "%d seconds"))
        {
            plugin.Configuration.IntervalSeconds = interval;
            plugin.Configuration.Save();
        }
    }
}
