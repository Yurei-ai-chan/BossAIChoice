using System;
using BossAIChoice.Core;
using Terraria;
using Terraria.ModLoader;

namespace BossAIChoice;

internal sealed class StatusCommand : ModCommand
{
    public override string Command => "bossai";

    public override CommandType Type => CommandType.Chat | CommandType.Console;

    public override string Usage => "/bossai [all]";

    public override string Description => Text("Status.Description");

    public override void Action(CommandCaller caller, string input, string[] args)
    {
        // The console has a thread of its own. As long as nobody is on the server, the game stands still, and with it the main thread.
        if (Main.dedServ && Netplay.HasClients)
            Main.QueueMainThreadAction(() => Report(caller, args));
        else
            Report(caller, args);
    }

    void Report(CommandCaller caller, string[] args)
    {
        var system = ModContent.GetInstance<ChoiceSystem>();
        var config = ModContent.GetInstance<ChoiceConfig>();
        // The settings may have changed while the game was paused. On a client this is only for the reasons: what is in force comes from
        // the server.
        system.Decide();
        var report = new StatusReport(system.Groups, group => system.AddedFor(group)?.Basis ?? config.ChoiceFor(group).Owner, Text);
        caller.Reply(Text("Status.Title", Mod.Version, report.NameOf(config.Default)));
        foreach (string line in report.Lines(all: args is [var option, ..] && option.Equals("all", StringComparison.OrdinalIgnoreCase)))
            caller.Reply(line);
    }

    string Text(string key, params object[] args) => Mod.GetLocalization(key).Format(args);
}
