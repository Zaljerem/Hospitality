using System.Runtime.CompilerServices;
using JetBrains.Annotations;
using Verse;

namespace Hospitality.Utilities;

internal static class CompUtility
{
    // Reloaded pawns can compare equal to old instances. Use reference identity
    // and let discarded pawns be collected even if they never despawned.
    private static readonly ConditionalWeakTable<Pawn, CompGuest> guestComps = new();

    [CanBeNull]
    public static CompGuest CompGuest(this Pawn pawn)
    {
        if (pawn == null) return null;
        //Log.Error($"Tried to get CompGuest for {pawn.ToStringSafe()}.\n{StackTraceUtility.ExtractStackTrace()}");
        if (guestComps.TryGetValue(pawn, out var comp)) return comp;

        comp = pawn.GetComp<CompGuest>();
        if (comp == null) return null;

        guestComps.Add(pawn, comp);
        return comp;
    }

    public static void OnPawnRemoved(Pawn pawn)
    {
        guestComps.Remove(pawn);
    }
}
