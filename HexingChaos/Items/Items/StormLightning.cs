using R2API;
using RoR2;
using RoR2.Items;
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Networking;
using static RainrotSharedUtils.Styling;
using static RainrotSharedUtils.Extensions;

[assembly: HG.Reflection.SearchableAttribute.OptIn]

namespace HexingChaos.Items
{
    public class StormLightning : ItemBase<StormLightning>
    {
        public static BuffDef NoLightningBuff;
        private static DamageTypeCombo lightningDamageTypeMeridian = new DamageTypeCombo(DamageType.LunarRuin, DamageTypeExtended.DamagePercentOfMaxHealth | DamageTypeExtended.ApplyBuffPermanently, DamageSource.NoneSpecified);
        private static DamageTypeCombo lightningDamageTypeNonMeridian = new DamageTypeCombo(DamageType.LunarRuin, DamageTypeExtended.DamagePercentOfMaxHealth, DamageSource.NoneSpecified);
        private static bool isMeridian = false;
        public static float strikeInterval = 7f;
        public static float strikeDelay = 1f;
        /// <summary>
        /// hyperbolic
        /// </summary>
        public static float strikeIntervalStack = 0.5f;
        public override string ItemName => "Hex of Flux";

        public override string ItemLangTokenName => "CURSELIGHTNING";

        public override string ItemPickupDesc => $"{HexTierColor("Ruinous lightning")} periodically strikes on your position.";

        public override string ItemFullDescription => $"Every {UtilityColor((strikeInterval + strikeDelay).ToString())} {StackText($"-{strikeIntervalStack.AsPercent()}")} seconds, {HexTierColor("ruinous lightning")} strikes on your position.";

        public override string ItemLore => "";

        public override ItemTier Tier => ItemTier.Hex;

        public override ItemTag[] ItemTags => new ItemTag[] { };

        public override GameObject ItemModel => LoadDropPrefab("PickupCurseLightning");//2

        public override Sprite ItemIcon => LoadItemIcon("texIconHexLightning");
        public override RoR2.ExpansionManagement.ExpansionDef RequiredExpansion => RainrotSharedUtils.SharedUtilsPlugin.dlc2;

        public override ItemDisplayRuleDict CreateItemDisplayRules()
        {
            return null;
        }

        public override void Init()
        {
            base.Init();
            NoLightningBuff = CreateAndAddBuff("bdHexLightningProtection", null, Color.white, false, false, isHidden: true);
        }

        public override void Hooks()
        {
            Stage.onServerStageBegin += SwitchLightningDamageType;
            //On.RoR2.LightningStormController.FireLightningBolt_Vector3 += LightningStormController_FireLightningBolt_Vector3;

            BuffIndex GetBuffIndex()
            {
                return NoLightningBuff.buffIndex;
            }

            On.RoR2.NetworkUIPromptController.SetParticipantMasterId += (orig, self, newMasterObjectInstanceId) =>
            {
                CharacterMaster current = self.currentParticipantMaster;
                orig(self, newMasterObjectInstanceId);
                BootlegPickupPickerPanelProtection(current, self.currentParticipantMaster);
            };
            On.RoR2.NetworkUIPromptController.OnControlEnd += (orig, self) =>
            {
                orig(self);
                self.ClearParticipant();
            };

            void BootlegPickupPickerPanelProtection(CharacterMaster currentParticipantMaster, CharacterMaster newParticipantMaster)
            {
                if (NetworkServer.active == false)
                    return;

                if (currentParticipantMaster != null && newParticipantMaster != currentParticipantMaster)
                {
                    CharacterBody body = currentParticipantMaster.GetBody();
                    if (body != null && body.HasBuff(GetBuffIndex()))
                    {
                        body.ClearTimedBuffs(GetBuffIndex());
                        while (body.HasBuff(GetBuffIndex()))
                            body.RemoveBuff(GetBuffIndex());
                    }
                }

                if (newParticipantMaster != null)
                {
                    CharacterBody body = newParticipantMaster.GetBody();
                    if (body != null && body.isPlayerControlled)
                    {
                        body.ClearTimedBuffs(GetBuffIndex());
                        while (body.HasBuff(GetBuffIndex()))
                            body.RemoveBuff(GetBuffIndex());
                        body.AddBuff(GetBuffIndex());
                    }
                }
            }
        }

        private void SwitchLightningDamageType(Stage obj)
        {
            isMeridian = obj.sceneDef.baseSceneName == "meridian";
        }

        private void LightningStormController_FireLightningBolt_Vector3(On.RoR2.LightningStormController.orig_FireLightningBolt_Vector3 orig, Vector3 position)
        {
            if (LightningStormController.instance.stormActive == false)
            {
                SendLightningStrike(position, LightningStormController.lightningPrefab, null);
            }
            orig(position);
        }

        public static void SendLightningStrike(Vector3 position, GameObject lightningPrefab, BlastAttack _blastInfo = null)
        {
            if (!NetworkServer.active)
            {
                //LightningStormController.SendLightningRequest(position);
                return;
            }
            LightningStrikeInstance lightningStrike = null;
            if (LightningStormController.instance != null)
            {
                lightningStrike = LightningStormController.GetPooledLightningStrike(lightningPrefab);
            }
            if (lightningStrike == null)
            {
                GameObject strikePrefab = Addressables.LoadAssetAsync<GameObject>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_DLC2_meridian_DisableSkillsLightning.LightningStrikeInstance_prefab).WaitForCompletion();
                GameObject strikeInstance = UnityEngine.GameObject.Instantiate(strikePrefab, position, Quaternion.identity);
                if(strikeInstance.TryGetComponent(out lightningStrike) == false)
                    return;
            }
            lightningStrike.blastDamageType = isMeridian ? lightningDamageTypeMeridian : lightningDamageTypeNonMeridian;
            lightningStrike.Initialize(position, _blastInfo, strikeDelay, true);
            LightningStormController.ReportLightningStrike(position);
        }
    }

    public class StormLightningBehavior : BaseItemBodyBehavior
    {
        [ItemDefAssociation(useOnServer = false, useOnClient = true)]
        private static ItemDef GetItemDef() => StormLightning.instance?.ItemsDef ?? null;
        public bool canStrike = true;
        public float strikeCountdown = 0;

        void OnEnable()
        {
            canStrike = true;
            strikeCountdown = 3f;
            TeleporterInteraction.onTeleporterFinishGlobal += DisableExodus;
        }

        void OnDisable()
        {
            TeleporterInteraction.onTeleporterFinishGlobal -= DisableExodus;
        }

        private void DisableExodus(TeleporterInteraction obj)
        {
            canStrike = false;
        }

        private float GetInterval()
        {
            return StormLightning.strikeDelay + StormLightning.strikeInterval * Util.ConvertAmplificationPercentageIntoReductionNormalizedInverted((stack - 1) * StormLightning.strikeIntervalStack);
        }
        private void FixedUpdate()
        {
            if (canStrike == false)
                return;

            if (body.HasBuff(DLC2Content.Buffs.HiddenRejectAllDamage) || body.HasBuff(StormLightning.NoLightningBuff))
            {
                strikeCountdown = Mathf.Max(strikeCountdown, 1f);
            }

            if (strikeCountdown > 0)
            {
                strikeCountdown -= Time.fixedDeltaTime;
                return;
            }
            strikeCountdown = GetInterval();
            StormLightning.SendLightningStrike(body.footPosition, LightningStormController.lightningPrefab, null);
        }
    }
}
