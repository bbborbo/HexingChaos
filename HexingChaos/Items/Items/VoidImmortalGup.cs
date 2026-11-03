using EntityStates;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using R2API;
using RainrotSharedUtils;
using RoR2;
using RoR2.CharacterAI;
using RoR2.ExpansionManagement;
using RoR2.Items;
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.AddressableAssets;
using static RainrotSharedUtils.Styling;

[assembly: HG.Reflection.SearchableAttribute.OptIn]
namespace HexingChaos.Items
{
    public class VoidImmortalGup : ItemBase<VoidImmortalGup>
    {
        public static float gipSpeedBase = 0.75f;
        public static float gipSpeedStack = 0.20f;
        public override string ItemName => "Hex of Inevitability";

        public override string ItemLangTokenName => "CURSEIMMORTALGUP";

        public override string ItemPickupDesc => $"You are chased by an {HexTierColor("immortal Gip")}.";

        public override string ItemFullDescription => $"You are chased by an {HexTierColor("immortal Gip")} that will {HexTierColor("instantly kill you")}. " +
            $"The {HexTierColor("immortal Gip")} moves {UtilityColor("0%")} faster {StackText("+" + gipSpeedStack.AsPercent())}.";

        public override string ItemLore => "";

        public override ItemTier Tier => ItemTier.Hex;

        public override ItemTag[] ItemTags => new ItemTag[] { ItemTag.CannotCopy };

        public override GameObject ItemModel => LoadDropPrefab("PickupCurseImmortalGup");//4

        public override Sprite ItemIcon => LoadItemIcon("texIconHexImmortalGup");
        public override ExpansionDef RequiredExpansion => RainrotSharedUtils.SharedUtilsPlugin.dlc1;

        public override ItemDisplayRuleDict CreateItemDisplayRules()
        {
            return null;
        }

        public override void Hooks()
        {
            On.RoR2.Util.GetBestBodyName += TheImmortalNameModifier;
            IL.RoR2.CharacterModel.UpdateOverlays += TheImmortalOverlay;
            On.RoR2.HealthComponent.TakeDamageProcess += HealthComponent_TakeDamageProcess;
            gupDamageSourceSet = MoreHexesPlugin.isDamageSourceLoaded;
            if(gupDamageSourceSet == false)
            {
                //On.EntityStates.Gup.GupSpikesState.OnEnter += GupDamageSource;
                IL.EntityStates.BasicMeleeAttack.OnEnter += GupDamageType;
                gupDamageSourceSet = true;
            }
        }

        private void TheImmortalOverlay(ILContext il)
        {
            ILCursor c = new ILCursor(il);

            bool b = c.TryGotoNext(MoveType.After,
                x => x.MatchLdsfld(typeof(RoR2Content.Buffs).FullName, nameof(RoR2Content.Buffs.HealingDisabled)),
                x => x.MatchCallOrCallvirt<RoR2.CharacterBody>(nameof(CharacterBody.HasBuff))
                );
            if(b == false)
            {
                SharedUtilsPlugin.DebugBreakpoint(nameof(TheImmortalOverlay));
                return;
            }
            c.Emit(OpCodes.Ldarg_0);
            c.EmitDelegate<Func<bool, CharacterModel, bool>>((hasBuff, self) =>
            {
                if (hasBuff)
                    return true;
                return self.body.HasBuff(ImmortalGupHelper.ImmortalSnailBuff);
            });
        }

        private string TheImmortalNameModifier(On.RoR2.Util.orig_GetBestBodyName orig, GameObject bodyObject)
        {
            string name = orig(bodyObject);
            CharacterBody body = bodyObject?.GetComponent<CharacterBody>();
            if (body && body.HasBuff(ImmortalGupHelper.ImmortalSnailBuff))
            {
                name = RoR2.Language.GetStringFormatted(ImmortalGupHelper.theImmortalNamePrefixToken, name);
            }
            return name;
        }

        private void GupDamageSource(On.EntityStates.Gup.GupSpikesState.orig_OnEnter orig, EntityStates.Gup.GupSpikesState self)
        {
            self.damageType.damageSource = DamageSource.Primary;
            orig(self);
        }

        private static bool gupDamageSourceSet = false;
        private void GupDamageType(ILContext il)
        {
            ILCursor c = new ILCursor(il);

            bool b = c.TryGotoNext(MoveType.Before,
                x => x.MatchStfld<OverlapAttack>(nameof(OverlapAttack.damageType))
                );
            if(b == false)
            {
                SharedUtilsPlugin.DebugBreakpoint(nameof(GupDamageType));
                return;
            }
            c.Emit(OpCodes.Ldarg_0);
            c.EmitDelegate<Func<DamageTypeCombo, BasicMeleeAttack, DamageTypeCombo>>((damageTypeIn, self) =>
            {
                if(self is EntityStates.Gup.GupSpikesState)
                {
                    damageTypeIn.damageSource = DamageSource.Primary;
                }
                return damageTypeIn;
            });
        }

        private void HealthComponent_TakeDamageProcess(On.RoR2.HealthComponent.orig_TakeDamageProcess orig, HealthComponent self, DamageInfo damageInfo)
        {
            if (self.gameObject != damageInfo.attacker && damageInfo.damageType.IsDamageSourceSkillBased)
            {
                if (damageInfo.attacker && damageInfo.attacker.TryGetComponent(out CharacterBody attackerBody))
                {
                    if (attackerBody.inventory != null && self.body.inventory != null)
                    {
                        int victimHexStack = self.body.inventory.GetItemCountPermanent(VoidImmortalGup.instance.ItemsDef);
                        int attackerGupStack = attackerBody.inventory.GetItemCountPermanent(ImmortalGupHelper.instance.ItemsDef);
                        if (attackerGupStack > 0 && victimHexStack > 0)
                        {
                            damageInfo.damage = 999999f;
                            damageInfo.procCoefficient = 999999f;
                            damageInfo.damageType = new DamageTypeCombo(
                                DamageType.BleedOnHit | DamageType.BlightOnHit | DamageType.BypassArmor | DamageType.BypassBlock | DamageType.BypassOneShotProtection | DamageType.ClayGoo | DamageType.CrippleOnHit | DamageType.Freeze2s | DamageType.IgniteOnHit | DamageType.LunarRuin | DamageType.LunarSecondaryRootOnHit | DamageType.PoisonOnHit | DamageType.SlowOnHit | DamageType.WeakOnHit,
                                DamageTypeExtended.Accelerant | DamageTypeExtended.DisableAllSkills | DamageTypeExtended.Frost | DamageTypeExtended.NanoBug | DamageTypeExtended.NoGravity,
                                damageInfo.damageType.damageSource);
                            damageInfo.crit = true;
                            damageInfo.procChainMask.AddProc(ProcType.SureProc);
                            damageInfo.force *= 10;
                        }
                    }
                }
            }
            orig(self, damageInfo);
        }
    }
    public class ImmortalGupBehavior : BaseItemBodyBehavior
    {
        [ItemDefAssociation(useOnServer = true, useOnClient = false)]
        private static ItemDef GetItemDef() => VoidImmortalGup.instance?.ItemsDef ?? null;
        private static SpawnCard gupSpawnCard => Addressables.LoadAssetAsync<SpawnCard>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_DLC1_Gup.cscGipBody_asset).WaitForCompletion();
        private CharacterMaster gupFriend;
        private BaseAI gupFriendAI;
        float verifyCountdown = 10;

        void OnEnable()
        {
        }

        void SpawnGup()
        {
            DirectorSpawnRequest directorSpawnRequest = new DirectorSpawnRequest(gupSpawnCard, new DirectorPlacementRule
            {
                placementMode = DirectorPlacementRule.PlacementMode.Approximate,
                minDistance = 10f,
                maxDistance = 40f,
                spawnOnTarget = base.transform
            }, RoR2Application.rng);
            directorSpawnRequest.onSpawnedServer = new Action<SpawnCard.SpawnResult>(OnGupMasterSpawned);
            directorSpawnRequest.teamIndexOverride = TeamIndex.Monster;
            DirectorCore.instance.TrySpawnObject(directorSpawnRequest);

            void OnGupMasterSpawned(SpawnCard.SpawnResult spawnResult)
            {
                GameObject spawnedInstance = spawnResult.spawnedInstance;
                if ((bool)spawnedInstance)
                {
                    gupFriend = spawnedInstance.GetComponent<CharacterMaster>();
                    if ((bool)gupFriend)
                    {
                        gupFriend.inventory.GiveItemPermanent(ImmortalGupHelper.instance.ItemsDef, stack);
                        gupFriend.inventory.GiveItemPermanent(RoR2Content.Items.TeleportWhenOob);
                    }
                    gupFriendAI = spawnedInstance.GetComponent<BaseAI>();
                }
            }
        }

        public override void OnInventoryRefresh()
        {
            base.OnInventoryRefresh();
            if(gupFriend == null)
            {
                SpawnGup();
                return;
            }
            VerifyGupStacks();
        }
        void VerifyGupStacks()
        {
            if (gupFriend != null)
            {
                int count = ImmortalGupHelper.instance.GetCount(gupFriend, true);
                int diff = count - stack;
                if(diff != 0)
                    gupFriend.inventory.GiveItemPermanent(ImmortalGupHelper.instance.ItemsDef, diff);
            }
        }
        void Update()
        {
            if (gupFriendAI == null)
                return;
            gupFriendAI.currentEnemy.gameObject = body.gameObject;
        }
        void FixedUpdate()
        {
            if (gupFriend == null)
                SpawnGup();

            verifyCountdown -= Time.fixedDeltaTime;
            if (verifyCountdown > 0)
                return;
            verifyCountdown = 10;
            VerifyGupStacks();
        }

        void OnDisable()
        {
            gupFriend.TrueKill();
        }
    }
}
