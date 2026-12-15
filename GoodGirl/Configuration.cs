using Dalamud.Configuration;
using System;

namespace GoodGirl;

[Serializable]
public class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 1;

    public float Volume { get; set; } = 1.0f;

    public int IntervalSeconds { get; set; } = 10;

    // The below exists just to make saving less cumbersome
    public void Save()
    {
        Plugin.PluginInterface.SavePluginConfig(this);
    }
}
