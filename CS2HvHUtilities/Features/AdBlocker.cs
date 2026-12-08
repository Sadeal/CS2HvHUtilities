using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using System.Text.RegularExpressions;
using CounterStrikeSharp.API.Modules.Commands;
using CounterStrikeSharp.API.Modules.Admin;
using cs2hvh_utilities.Extensions;
using System.Numerics;

namespace cs2hvh_utilities.Features;

public class AdBlocker
{
    private readonly Plugin _plugin;
    public bool useBlockerName;
    public string blockedNameChangeTo;
    public bool useBlockerChat;
    public string messageToChat;
    private int currentChangeName = 0;

    public AdBlocker(Plugin plugin)
    {
        _plugin = plugin;
        _plugin.RegisterFakeConVars(this);
        useBlockerName = _plugin.Config.AdvertiseBlockerName;
        blockedNameChangeTo = _plugin.Config.CustomPhrasesSettings.AdvertiseNameChangeTo;
        useBlockerChat = _plugin.Config.AdvertiseBlockerChat;
        messageToChat = _plugin.Config.CustomPhrasesSettings.AdvertiseBlockerMessage;
    }

    private static bool IsAdmin(CCSPlayerController player)
    {
        return AdminManager.PlayerHasPermissions(player, "@css/map")
            || AdminManager.PlayerHasPermissions(player, "@css/rcon")
            || AdminManager.PlayerHasPermissions(player, "@css/root");
    }
    public HookResult OnPlayerChat(CCSPlayerController? player, CommandInfo commandInfo)
    {
        if (!useBlockerChat)
            return HookResult.Continue;

        if (player == null || !player.IsValid || player.IsBot || player.AuthorizedSteamID == null)
            return HookResult.Continue;

        if (IsAdmin(player))
            return HookResult.Continue;

        var message = commandInfo.GetCommandString.Trim();

        if (string.IsNullOrWhiteSpace(message))
            return HookResult.Continue;

        if (isAd(message))
        {
            player.PrintToChat($"{Colors.FormatMessage(_plugin.Config.ChatPrefix)} {Colors.FormatMessage(messageToChat)}");
            return HookResult.Stop;
        }

        return HookResult.Continue;
    }

    public HookResult OnRoundStart(EventRoundStart @event, GameEventInfo info)
    {
        if (!useBlockerName)
            return HookResult.Continue;

        CheckAndFixPlayerNames(Utilities.GetPlayers());
        return HookResult.Continue;
    }

    public HookResult OnRoundPreStart(EventRoundPrestart @event, GameEventInfo info)
    {
        if (!useBlockerName)
            return HookResult.Continue;

        CheckAndFixPlayerNames(Utilities.GetPlayers());
        return HookResult.Continue;
    }

    public HookResult OnRoundEnd(EventRoundEnd @event, GameEventInfo info)
    {
        if (!useBlockerName)
            return HookResult.Continue;

        CheckAndFixPlayerNames(Utilities.GetPlayers());
        return HookResult.Continue;
    }

    public HookResult OnPlayerConnect(EventPlayerConnectFull @event, GameEventInfo info)
    {
        if (!useBlockerName)
            return HookResult.Continue;

        var player = @event.Userid;

        if (player == null || !player.IsValid || player.IsBot)
            return HookResult.Continue;

        if (IsAdmin(player))
            return HookResult.Continue;

        CheckAndFixName(player);
        return HookResult.Continue;
    }

    private void CheckAndFixPlayerNames(List<CCSPlayerController> players)
    {
        for (var i = 0; i < players.Count; i++)
        {
            if (players[i] == null || !players[i].IsValid || players[i].IsBot)
                continue;

            if (IsAdmin(players[i]))
                continue;

            CheckAndFixName(players[i]);
        }
    }

    private static readonly string[] AllowedDomains =
    {
        "neverlose.cc",
        "skeet.cc",
        "gamesense.pub",
        "astral.rip",
        "plaguecheat.cc",
        "compkiller.net",
        "primordial.dev",
        "monolith.club",
        "perception.cx",
        "bankroll.su",
        "melatonin.win",
        "kidua.net",
        "aimware.net",
        "nixware.cc",
        "fatality.win",
        "ev0lve.xyz",
        "tracele.ss"
    };

    private static bool IsAllowedDomainName(string name)
    {
        foreach (var domain in AllowedDomains)
        {
            int idx = name.IndexOf(domain, StringComparison.OrdinalIgnoreCase);
            if (idx < 0) continue;

            int afterDomain = idx + domain.Length;
            if (afterDomain >= name.Length || name[afterDomain] is ' ' or ' ')
                return true;

            char next = name[afterDomain];
            if (next is '/' or '?' or '#' or ':')
                continue;

            return true;
        }
        return false;
    }

    private void CheckAndFixName(CCSPlayerController player)
    {
        if (IsAllowedDomainName(player.PlayerName))
            return;

        if (isAd(player.PlayerName))
        {
            player.PrintToChat($"{Colors.FormatMessage(_plugin.Config.ChatPrefix)} {Colors.FormatMessage(messageToChat)}");
            player.PlayerName = GetNewName(blockedNameChangeTo);
            currentChangeName += 1;
            Utilities.SetStateChanged(player, "CBasePlayerController", "m_iszPlayerName");
        }
        else if (player.PlayerName.Length > 32)
        {
            var newName = Colors.RemoveFromMessage(_plugin.Config.ChatPrefix) + " TooLongName";
            if (newName.Length > 32)
                newName = "TooLongName";
            player.PlayerName = newName;
            Utilities.SetStateChanged(player, "CBasePlayerController", "m_iszPlayerName");
        }
    }

    private string GetNewName(string names)
    {
        var list = names.Split(',');
        var index = list.Length;
        var delimer = currentChangeName > 0 ? currentChangeName : 1;
        for (var i = 0; i < (int)(list.Length / delimer); i++)
        {
            if (index > currentChangeName)
                break;
            currentChangeName -= index;
        }

        return list[currentChangeName];
    }

    public bool isAd(string text)
    {
        if (string.IsNullOrEmpty(text))
            return false;

        string[] patterns = {
            @"https?",
            @"www\.",
            @"\.(ru|com|net|org|info|biz|io|co|me|tv|pro|app|dev|online|site|store|shop|club|top|xyz|space|pw|cc|gg|live|win|guru|market|su|рф|ua|by|kz|uk|de|fr|it|es|pl|nl|se|no|fi|dk|cz|sk|hu|ro|bg|hr|lt|lv|ee|tr|cn|jp|kr|in|br|ar|mx|au|ca|us|rip)",
            @"funpay.",
            @"lots/",
            @"market/",
            @"item\?id",
            @"offer\?id",
            @"resources/",
            @"t\.me",
            @"@\S+",
            @"buy\s+cfg",
            @"connect.+",
            @"(?:\d{1,3}\.){3}\d{1,3}(?::\d+)?",
            @"discord\.gg",
            @"invite/",
            @"id\=([a-zA-Z0-9]{6})",
            @"id([a-zA-Z0-9]{6})"
        };

        foreach (string pattern in patterns)
        {
            if (Regex.IsMatch(text, pattern, RegexOptions.IgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}