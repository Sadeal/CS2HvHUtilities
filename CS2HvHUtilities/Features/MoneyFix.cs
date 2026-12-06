using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Cvars;

namespace cs2hvh_utilities.Features;

public class MoneyFix
{
    private readonly Plugin _plugin;
    public static readonly FakeConVar<bool> hvh_money_fix = new("hvh_money_fix", "Give {mp_maxmoney} to player on spawn if not a pistol round", true, ConVarFlags.FCVAR_REPLICATED);

    public MoneyFix(Plugin plugin)
    {
        _plugin = plugin;
        _plugin.RegisterFakeConVars(this);
        hvh_money_fix.Value = _plugin.Config.FixMoneyOnJoin;
    }

    public HookResult OnPlayerSpawn(EventPlayerSpawn @event, GameEventInfo info)
    {
        if (!hvh_money_fix.Value)
            return HookResult.Continue;

        var player = @event.Userid;

        if(player == null || !player.IsValid)
            return HookResult.Continue;

        var gamerules = Utilities.GetGameRules();
        var moneyServices = player.InGameMoneyServices;
        if (gamerules is null || moneyServices is null)
            return HookResult.Continue;

        var maxRounds = ConVar<int>.Find("mp_maxrounds")?.Value ?? 24;
        var halfTimeEnabled = ConVar<bool>.Find("mp_halftime")?.Value ?? false;
        var secondHalfFirstRound = halfTimeEnabled ? maxRounds / 2 : 0;

        if (gamerules.ITotalRoundsPlayed != 0 && gamerules.ITotalRoundsPlayed != secondHalfFirstRound)
        {
            var maxMoney = ConVar<int>.Find("mp_maxmoney")?.Value ?? 16000;

            moneyServices.Account += maxMoney - moneyServices.Account;

            Console.WriteLine($"[Utils] Giving spawned player money");
        }

        return HookResult.Continue;
    }
}
