using R2API;
using RoR2;
using RoR2.ExpansionManagement;
using SwanSongExtended.Storms;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using UnityEngine;
using static RainrotSharedUtils.Styling;

namespace HexingChaos.Items
{
    public class SwanFasterStorm : ItemBase<SwanFasterStorm>
    {
        public override bool GetPrerequisites()
        {
            if (MoreHexesPlugin.isSwanSongLoaded == false)
                return false;
            return GetStormsEnabled();
        }
        [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
        private static bool GetStormsEnabled()
        {
            return SwanSongExtended.Storms.StormsCore.stormsEnabled;
        }
        public static float stormTimeReductionSeconds = 40f;
        public static float stormTimeReductionSecondsStack = 20f;
        /// <summary>
        /// hyperbolic
        /// </summary>
        public static float strikeIntervalStack = 0.5f;
        public override string ItemName => "Hex of Pressure";

        public override string ItemLangTokenName => "CURSEFASTERSTORM";

        public override string ItemPickupDesc => $"The Storm will appear {HexTierColor(stormTimeReductionSeconds.ToString() + " seconds sooner")}.";

        public override string ItemFullDescription => $"The Storm will appear {HexTierColor(stormTimeReductionSeconds.ToString() + " seconds")} {StackText("-" + stormTimeReductionSecondsStack)} sooner.";

        public override string ItemLore => "";

        public override ItemTier Tier => ItemTier.Hex;

        public override ItemTag[] ItemTags => new ItemTag[] { ItemTag.AIBlacklist, ItemTag.CannotCopy, ItemTag.CannotMagnify, ItemTag.DeathAffixBlacklist, ItemTag.BrotherBlacklist, ItemTag.DevotionBlacklist, ItemTag.ExtractorUnitBlacklist };

        public override GameObject ItemModel => LoadDropPrefab("PickupCurseFasterStorm");//5

        public override Sprite ItemIcon => LoadItemIcon("texIconHexFasterStorms");
        public override ExpansionDef RequiredExpansion => SwanSongExtended.SwanSongPlugin.expansionDefSS2;

        public override ItemDisplayRuleDict CreateItemDisplayRules()
        {
            return null;
        }

        public override void Hooks()
        {
            if(StormsCore.stormsEnabled == true)
                StormsCore.GetStormDelayModifierSeconds += StormDelayer;
        }

        // sender is a StormController, but naming that type here breaks reflection over this class when Swan Song isn't installed
        private void StormDelayer(object sender, ref float delayModifier)
        {
            float reduction = GetStackValue(stormTimeReductionSeconds, stormTimeReductionSecondsStack, Util.GetItemCountForTeam(TeamIndex.Player, ItemsDef.itemIndex, true, true));

            delayModifier -= reduction;
        }
    }
}
