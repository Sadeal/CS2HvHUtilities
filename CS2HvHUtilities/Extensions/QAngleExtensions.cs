using CounterStrikeSharp.API.Modules.Utils;

namespace cs2hvh_utilities.Extensions;

public static class QAngleExtensions
{
    public static bool IsValid(this QAngle angle)
    {
        return
            angle.X is >= -179f and <= 179f &&
            angle.Y is >= -180.0f and <= 180.0f &&
            angle.Z is >= -180.0f and <= 180.0f;
    }

    public static void Fix(this QAngle angle)
    {
        angle.X = float.IsFinite(angle.X) ? Math.Clamp(MathF.IEEERemainder(angle.X, 360f), -89f, 89f) : 0f;
        angle.Y = float.IsFinite(angle.Y) ? MathF.IEEERemainder(angle.Y, 360f) : 0f;
        angle.Z = 0f;
    }
}
