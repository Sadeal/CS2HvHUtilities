using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Admin;
using CounterStrikeSharp.API.Modules.Cvars;
using CounterStrikeSharp.API.Modules.Cvars.Validators;
using CounterStrikeSharp.API.Modules.Entities.Constants;
using CounterStrikeSharp.API.Modules.Memory.DynamicFunctions;
using CounterStrikeSharp.API.Modules.Utils;
using cs2hvh_utilities.Extensions;

namespace cs2hvh_utilities.Features;

public class WeaponRestrict
{
    private static readonly Dictionary<ItemDefinition, string> PrimaryWeapons = new()
    {
        [ItemDefinition.MP9] = "weapon_mp9",
        [ItemDefinition.MAC_10] = "weapon_mac10",
        [ItemDefinition.PP_BIZON] = "weapon_bizon",
        [ItemDefinition.MP7] = "weapon_mp7",
        [ItemDefinition.UMP_45] = "weapon_ump45",
        [ItemDefinition.P90] = "weapon_p90",
        [ItemDefinition.MP5_SD] = "weapon_mp5sd",
        [ItemDefinition.FAMAS] = "weapon_famas",
        [ItemDefinition.GALIL_AR] = "weapon_galilar",
        [ItemDefinition.M4A4] = "weapon_m4a1",
        [ItemDefinition.M4A1_S] = "weapon_m4a1_silencer",
        [ItemDefinition.AK_47] = "weapon_ak47",
        [ItemDefinition.AUG] = "weapon_aug",
        [ItemDefinition.SG_553] = "weapon_sg556",
        [ItemDefinition.SSG_08] = "weapon_ssg08",
        [ItemDefinition.AWP] = "weapon_awp",
        [ItemDefinition.SCAR_20] = "weapon_scar20",
        [ItemDefinition.G3SG1] = "weapon_g3sg1",
        [ItemDefinition.NOVA] = "weapon_nova",
        [ItemDefinition.XM1014] = "weapon_xm1014",
        [ItemDefinition.MAG_7] = "weapon_mag7",
        [ItemDefinition.SAWED_OFF] = "weapon_sawedoff",
        [ItemDefinition.M249] = "weapon_m249",
        [ItemDefinition.NEGEV] = "weapon_negev",
    };

    public static readonly FakeConVar<int> hvh_restrict_awp = new("hvh_restrict_awp", "Restrict awp to X per team", -1, ConVarFlags.FCVAR_REPLICATED, new RangeValidator<int>(-1, int.MaxValue));
    public static readonly FakeConVar<int> hvh_restrict_scout = new("hvh_restrict_scout", "Restrict scout to X per team", -1, ConVarFlags.FCVAR_REPLICATED, new RangeValidator<int>(-1, int.MaxValue));
    public static readonly FakeConVar<int> hvh_restrict_auto = new("hvh_restrict_auto", "Restrict autosniper to X per team", -1, ConVarFlags.FCVAR_REPLICATED, new RangeValidator<int>(-1, int.MaxValue));
    public static readonly FakeConVar<string> hvh_allow_only_weapons = new("hvh_allow_only_weapons", "Allows only selected primary weapons", "", ConVarFlags.FCVAR_REPLICATED);

    private readonly Plugin _plugin;

    public WeaponRestrict(Plugin plugin)
    {
        _plugin = plugin;
        _plugin.RegisterFakeConVars(this);
    }

    public HookResult OnWeaponCanAcquire(DynamicHook hook)
    {
        var allowList = hvh_allow_only_weapons.Value;
        if (string.IsNullOrWhiteSpace(allowList) && hvh_restrict_awp.Value < 0 &&
            hvh_restrict_scout.Value < 0 && hvh_restrict_auto.Value < 0)
            return HookResult.Continue;

        var item = hook.GetParam<CEconItemView>(1);
        if (item is null || item.Handle == IntPtr.Zero)
            return HookResult.Continue;

        var itemDefinition = (ItemDefinition)item.ItemDefinitionIndex;
        var (weaponName, limit, outsideAllowList) = GetRestriction(itemDefinition, allowList);
        if (weaponName is null || limit < 0)
            return HookResult.Continue;

        if (_plugin.Config.AllowAllWeaponsOnWarmup && Utilities.GetGameRules()?.WarmupPeriod == true)
            return HookResult.Continue;

        var itemServices = hook.GetParam<CCSPlayer_ItemServices>(0);
        if (itemServices is null || itemServices.Handle == IntPtr.Zero)
            return HookResult.Continue;

        var player = itemServices.Pawn.Value?.Controller.Value?.As<CCSPlayerController>();
        if (player is not { IsValid: true, PawnIsAlive: true })
            return HookResult.Continue;

        if (!outsideAllowList && (CanIgnoreTeamLimit(player) ||
            (limit > 0 && GetWeaponCountInTeam(itemDefinition, player.Team) < limit)))
            return HookResult.Continue;

        if (hook.GetParam<AcquireMethod>(2) == AcquireMethod.PickUp)
        {
            hook.SetReturn(AcquireResult.InvalidItem);
            return HookResult.Stop;
        }

        hook.SetReturn(AcquireResult.AlreadyOwned);
        var message = _plugin.FormatString(_plugin.Config.CustomPhrasesSettings.WeaponRestrictPhrase, new()
        {
            ["WeaponName"] = weaponName["weapon_".Length..].ToUpperInvariant(),
            ["RestrictAmount"] = limit
        });
        Server.NextFrame(() =>
        {
            if (player.IsValid)
                player.PrintToChat($"{Colors.FormatMessage(_plugin.Config.ChatPrefix)} {message}");
        });
        return HookResult.Stop;
    }

    private bool CanIgnoreTeamLimit(CCSPlayerController player)
    {
        var allowedFlag = _plugin.Config.AllowWeaponsForFlag;
        if (string.IsNullOrEmpty(allowedFlag))
            allowedFlag = "@css/restrict";

        return AdminManager.PlayerHasPermissions(player, "@css/root") ||
               AdminManager.PlayerHasPermissions(player, allowedFlag);
    }

    private static (string? Name, int Limit, bool OutsideAllowList) GetRestriction(ItemDefinition item, string allowList)
    {
        if (!PrimaryWeapons.TryGetValue(item, out var weaponName))
            return (null, -1, false);

        var allowedWeapons = allowList.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (allowedWeapons.Length > 0 && !allowedWeapons.Any(allowed => MatchesWeaponName(allowed, weaponName)))
            return (weaponName, 0, true);

        var teamLimit = item switch
        {
            ItemDefinition.AWP => hvh_restrict_awp.Value,
            ItemDefinition.SSG_08 => hvh_restrict_scout.Value,
            ItemDefinition.SCAR_20 or ItemDefinition.G3SG1 => hvh_restrict_auto.Value,
            _ => -1
        };
        return (weaponName, teamLimit, false);
    }

    private static bool MatchesWeaponName(string allowed, string weaponName)
    {
        if (!allowed.StartsWith("weapon_", StringComparison.OrdinalIgnoreCase))
            allowed = "weapon_" + allowed;
        if (allowed.Equals("weapon_m4a4", StringComparison.OrdinalIgnoreCase))
            allowed = "weapon_m4a1";

        return allowed.Equals(weaponName, StringComparison.OrdinalIgnoreCase);
    }

    private static int GetWeaponCountInTeam(ItemDefinition item, CsTeam team)
    {
        return Utilities.GetPlayers()
            .Where(player => player.IsValid && player.Team == team)
            .Sum(player => player.PlayerPawn.Value?.WeaponServices?.MyWeapons.Count(handle =>
                handle.IsValid && handle.Value is { IsValid: true } weapon &&
                weapon.AttributeManager.Item.ItemDefinitionIndex == (ushort)item) ?? 0);
    }
}
