using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Hospitality.Utilities;
using JetBrains.Annotations;
using RimWorld;
using Verse;

namespace Hospitality.Patches;

internal static class Pawn_HealthTracker_MakeDowned_Patch
{
    [UsedImplicitly]
    public static void DropAndForbidEverythingReplacement(this Pawn pawn, bool keepInventoryAndEquipmentIfInBed, bool rememberPrimary)
    {
        if (ShouldDrop(pawn))
        {
            // PR #15 (mrbeverage): preserve vanilla's dropped-weapon memory so a
            // recovered pawn can fetch its weapon; the friendly-pawn gate stays above.
            pawn.DropAndForbidEverything(keepInventoryAndEquipmentIfInBed, rememberPrimary);
        }

        // Is not hostile, do nothing
    }

    private static bool ShouldDrop(Pawn pawn)
    {
        if (pawn == null || pawn.IsColonist || pawn.IsSlaveOfColony || pawn.IsPrisonerOfColony) return true; // Only affect guests and caravans (who might come in, get drunk and drop all their loot)
        return !ModSettings_Hospitality.disableFriendlyGearDrops || pawn.Faction == null || pawn.HostileTo(Faction.OfPlayer) || pawn.Faction == Faction.OfPlayer;
    }

    [UsedImplicitly]
    public static void DropAllEquipmentReplacement(this Pawn_EquipmentTracker equipment, IntVec3 pos, bool forbid = true, bool rememberPrimary = false)
    {
        if (ShouldDrop(equipment.pawn))
        {
            // Forward the same weapon-memory flag for equipment-only drops too.
            equipment.DropAllEquipment(pos, forbid, rememberPrimary);
        }

        // Is not hostile, do nothing
    }

    /// <summary>
    ///     Friendly pawns shouldn't litter all their stuff when they get downed.
    /// </summary>
    [HarmonyPatch(typeof(Pawn_HealthTracker), nameof(Pawn_HealthTracker.MakeDowned))]
    public class MakeDowned
    {
        private static readonly MethodInfo original = AccessTools.Method(typeof(Pawn), nameof(Pawn.DropAndForbidEverything));
        private static readonly MethodInfo replacement = AccessTools.Method(typeof(Pawn_HealthTracker_MakeDowned_Patch), nameof(DropAndForbidEverythingReplacement));

        public static void Postfix(Pawn_HealthTracker __instance)
        {
            if (__instance.pawn.Spawned)
            {
                var compGuest = __instance.pawn.CompGuest();
                if (compGuest != null) compGuest.wasDowned = true;
            }
        }

        [HarmonyTranspiler]
        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> source)
        {
            //Log.Message($"Hospitality patching: {original?.FullDescription()} >> {replacement?.FullDescription()}");
            foreach (var instruction in source)
            {
                //IL_00d3: callvirt instance void Verse.Pawn::DropAndForbidEverything(bool)
                if (instruction.opcode == OpCodes.Callvirt && instruction.operand.Equals(original))
                {
                    //Log.Message($"Replaced instruction {instruction.operand} with {replacement}.");
                    yield return instruction.Clone(replacement);
                }
                else yield return instruction;
            }
        }
    }

    /// <summary>
    ///     Upon loading, downed pawns spill their stuff. Do the check.
    /// </summary>
    [HarmonyPatch(typeof(Pawn_EquipmentTracker), nameof(Pawn_EquipmentTracker.Notify_PawnSpawned))]
    public class Notify_PawnSpawned
    {
        private static readonly MethodInfo original = AccessTools.Method(typeof(Pawn_EquipmentTracker), nameof(Pawn_EquipmentTracker.DropAllEquipment));
        private static readonly MethodInfo replacement = AccessTools.Method(typeof(Pawn_HealthTracker_MakeDowned_Patch), nameof(DropAllEquipmentReplacement));

        [HarmonyTranspiler]
        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> source)
        {
            foreach (var instruction in source)
            {
                //IL_004a: call instance void Verse.Pawn_EquipmentTracker::DropAllEquipment(valuetype Verse.IntVec3, bool)
                if (instruction.opcode == OpCodes.Call && instruction.operand.Equals(original))
                {
                    //Log.Message($"Replaced instruction {instruction.operand} with {replacement}.");
                    var replaced = instruction.Clone(replacement);
                    yield return replaced;
                }
                else yield return instruction;
            }
        }
    }
}
