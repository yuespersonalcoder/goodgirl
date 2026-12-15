using Dalamud.Game.Command;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Game.ClientState.Conditions;
using System.IO;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin.Services;
using GoodGirl.Windows;
using System;
using System.Collections.Generic;

namespace GoodGirl;

public sealed class Plugin : IDalamudPlugin
{
    [PluginService] internal static IDalamudPluginInterface PluginInterface { get; private set; } = null!;
    [PluginService] internal static ITextureProvider TextureProvider { get; private set; } = null!;
    [PluginService] internal static ICommandManager CommandManager { get; private set; } = null!;
    [PluginService] internal static IClientState ClientState { get; private set; } = null!;
    [PluginService] internal static IObjectTable ObjectTable { get; private set; } = null!;
    [PluginService] internal static IPlayerState PlayerState { get; private set; } = null!;
    [PluginService] internal static IDataManager DataManager { get; private set; } = null!;
    [PluginService] internal static IPluginLog Log { get; private set; } = null!;
    [PluginService] internal static IDutyState DutyState { get; private set; } = null!;
    [PluginService] internal static IFramework Framework { get; private set; } = null!;
    [PluginService] internal static ICondition Condition { get; private set; } = null!;

    private const string CommandName = "/goodgirl";
    private DateTime nextVoiceTime;
    private bool wasInCombat;
    private bool wasDead;
    private bool wasInDuty;

    private TimeSpan interval => TimeSpan.FromSeconds(Configuration.IntervalSeconds);

    private readonly Random random = new();

    private readonly string praiseVoiceDirectory = Path.Combine(PluginInterface.AssemblyLocation.Directory!.FullName, "VoiceLines", "Praise");
    private readonly string deathVoiceDirectory = Path.Combine(PluginInterface.AssemblyLocation.Directory!.FullName, "VoiceLines", "Death");
    private string? lastPraiseVoice;
    private string? lastDeathVoice;

    public Configuration Configuration { get; init; }

    public readonly WindowSystem WindowSystem = new("SamplePlugin");
    private MainWindow MainWindow { get; init; }
    private VoicePlayer VoicePlayer { get; init; }

    public Plugin()
    {
        Configuration = PluginInterface.GetPluginConfig() as Configuration ?? new Configuration();
        VoicePlayer = new VoicePlayer(Log);
        VoicePlayer.Volume = Configuration.Volume;

        // You might normally want to embed resources and load them from the manifest stream
        var goatImagePath = Path.Combine(PluginInterface.AssemblyLocation.Directory?.FullName!, "goat.png");

        MainWindow = new MainWindow(this, goatImagePath);
        WindowSystem.AddWindow(MainWindow);
        CommandManager.AddHandler(CommandName, new CommandInfo(OnCommand)
        {
            HelpMessage = "A useful message to display in /xlhelp"
        });

        // Tell the UI system that we want our windows to be drawn through the window system
        PluginInterface.UiBuilder.Draw += WindowSystem.Draw;

        // Adds another button doing the same but for the main ui of the plugin
        PluginInterface.UiBuilder.OpenMainUi += ToggleMainUi;

        Framework.Update += OnFrameworkUpdate;

        // Add a simple message to the log with level set to information
        // Use /xllog to open the log window in-game
        // Example Output: 00:57:54.959 | INF | [SamplePlugin] ===A cool log message from Sample Plugin===
        Log.Information($"===A cool log message from {PluginInterface.Manifest.Name}===");
    }

    private void OnFrameworkUpdate(IFramework framework)
    {
        bool inDuty = DutyState.IsDutyStarted;
        var player = ObjectTable.LocalPlayer;

        //check if we left a duty
        if(!inDuty)
        {
            if (wasInDuty)
            {
                wasInDuty = false;
                wasInCombat = false;
                wasDead = false;

                Log.Information("GG: Duty ended.");
            }

            return;
        }

        //check if we're entering
        if (!wasInDuty) 
        {
            wasInDuty = true;
            wasInCombat = false;
            wasDead = false; //unless we enter dead monkaw

            nextVoiceTime = DateTime.UtcNow + interval;

            Log.Information("GG: Duty started.");
        }

        //confirmed we're in a duty
        if(player == null) { return; }

        //check if you're a good girl or not
        bool isDead = player.CurrentHp == 0;
        bool inCombat = Condition[ConditionFlag.InCombat];
        if(isDead && !wasDead)
        {
            //we just fucking died
            wasDead = true;
            Log.Information("GG: Dead.");
            if( inCombat || wasInCombat) { OnBadGirl(); }
        }

        //check if we got res
        if (!isDead && wasDead)
        {
            wasDead = false;
            nextVoiceTime = DateTime.UtcNow + interval;
            Log.Information("GG: we living");
        }

        //detect entering combat
        if (inCombat && !wasInCombat)
        {
            nextVoiceTime = DateTime.UtcNow + interval;
            Log.Information("GG: Combat started");
        }

        //detect leaving combat
        if (!inCombat && wasInCombat)
        {
            Log.Information("GG: Combat ended.");
        }

        wasInCombat = inCombat;

        //if we're dead or not in combat we don't need to play positive affirmations
        if (isDead || !inCombat) { return; }

        //if we're alive check if it's been long enough to be praised
        if (DateTime.UtcNow >= nextVoiceTime)
        {
            OnGoodGirl();
            nextVoiceTime = DateTime.UtcNow + interval;
        }
    }

    private void OnBadGirl()
    {
        PlayRandomVoiceLine(deathVoiceDirectory, ref lastDeathVoice);
    }

    private void OnGoodGirl()
    {
        PlayRandomVoiceLine(praiseVoiceDirectory, ref lastPraiseVoice);
    }

    public void Dispose()
    {
        // Unregister all actions to not leak anything during disposal of plugin
        Framework.Update -= OnFrameworkUpdate;
        PluginInterface.UiBuilder.Draw -= WindowSystem.Draw;
        PluginInterface.UiBuilder.OpenMainUi -= ToggleMainUi;
        
        WindowSystem.RemoveAllWindows();

        MainWindow.Dispose();

        CommandManager.RemoveHandler(CommandName);
        VoicePlayer.Dispose();
    }

    private void OnCommand(string command, string args)
    {
        // In response to the slash command, toggle the display status of our main ui
        MainWindow.Toggle();
    }
    
    public void ToggleMainUi() => MainWindow.Toggle();

    private void PlayRandomVoiceLine(string directory, ref string? lastVoice)
    {
        if (!Directory.Exists(directory))
        {
            Log.Warning($"GG: Voice directory not found: {directory}");
            return;
        }

        var files = Directory.GetFiles(directory, "*.wav");
        if(files.Length == 0)
        {
            Log.Warning($"GG: No WAV files found in {directory}");
            return;
        }

        var availableFiles = new List<string>();
        foreach (var file in files)
        {
            if (files.Length == 1 || file != lastVoice)
            {
                availableFiles.Add(file);
            }
        }

        var selectedFile = availableFiles[random.Next(availableFiles.Count)];
        lastVoice = selectedFile;
        VoicePlayer.Volume = Configuration.Volume;
        VoicePlayer.Play(selectedFile);
    }
}
