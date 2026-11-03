using R2API;
using RoR2;
using RoR2.Items;
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using static RainrotSharedUtils.Styling;
using static RainrotSharedUtils.SharedUtilsPlugin;
using RoR2.Projectile;
using HexingChaos.Modules;
using UnityEngine.Networking;
using MonoMod.Cil;

[assembly: HG.Reflection.SearchableAttribute.OptIn]
namespace HexingChaos.Items
{
    public class CollectiveExodus : ItemBase<CollectiveExodus>
    {
        public static string[] exodusLeaveText = new string[]
        {
            "Wait, where'd it go!?",
            "Is your fridge running..?",
            "Something is off...",
            "Must've been the wind?",
            "L8r!",
            "What's a 'Hallowed' item?",
            "Butterfingers!",
            "Am I forgetting something?",
            "My people need me!!"
        };
        internal static bool canExodusGlobal;
        public static BuffDef ExodusHolderBuff;
        public static GameObject exodusProjectilePrefab;
        public static float exodusInterval = 10f;
        public static float exodusChanceBase = 40f;
        public static float exodusChanceStack = 5f;
        public static float yawSpread = 270;
        private string pickupName => "ItemIndex.ITEM_" + this.ItemLangTokenName;
        public override string ItemName => "Hex of Exodus";

        public override string ItemLangTokenName => "CURSEEXODUS";

        public override string ItemPickupDesc => $"Does {HexTierColor("nothing..?")}";

        public override string ItemFullDescription => $"Does {HexTierColor("nothing..?")} {UtilityColor("Unaffected by luck")}.";

        public override string ItemLore => "";

        public override ItemTier Tier => ItemTier.Hex;

        public override ItemTag[] ItemTags => new ItemTag[] { ItemTag.CannotCopy };

        public override GameObject ItemModel => LoadDropPrefab("PickupCurseExodus");//6

        public override Sprite ItemIcon => LoadItemIcon("texIconHexExodus");
        public override RoR2.ExpansionManagement.ExpansionDef RequiredExpansion => RainrotSharedUtils.SharedUtilsPlugin.dlc3;

        public override ItemDisplayRuleDict CreateItemDisplayRules()
        {
            return null;
        }

        public override void Init()
        {
            base.Init();
            LoadAsync<GameObject>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_DLC3_Items_TransferDebuffOnHit.TransferDebuffOnHitProjectile_prefab, CreateExodusProjectile);
            ExodusHolderBuff = CreateAndAddBuff("bdExodusHolder", LoadBuffIcon("texBuffExodusHolder"), Color.white, true, false);
        }

        private void CreateExodusProjectile(GameObject transferDebuffOnHitProjectile)
        {
            exodusProjectilePrefab = transferDebuffOnHitProjectile.InstantiateClone("HexExodusProjectile", true);

            if(exodusProjectilePrefab.TryGetComponent(out ProjectileControllerTrigger pct))
            {
                LoadAsync<GameObject>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_DLC3_Items_TransferDebuffOnHit.TransferDebuffOnHitProjectileGhost_prefab, (transferDebuffOnHitProjectileGhost) =>
                {
                    GameObject ghost = transferDebuffOnHitProjectileGhost.InstantiateClone("HexExodusProjectileGhost", false);
                    pct.ghostPrefab = ghost;
                    pct.ghostPrefabAddress = null;

                    Transform modelHolder = ghost.transform.GetChild(0);
                    Transform spinner = modelHolder.GetChild(0);
                    //PickupTransferDebuffOnHit
                    spinner.GetChild(0).gameObject.SetActive(false);
                    UnityEngine.GameObject.Instantiate(ItemModel, spinner);

                    Transform aura = ghost.transform.GetChild(1);
                    Transform sphere = aura.GetChild(0);
                    if(sphere.gameObject.TryGetComponent(out MeshRenderer mr))
                    {
                        Material mat = UnityEngine.Object.Instantiate(mr.material);
                        mat.SetColor("_TintColor", new Color32(0, 160, 34, 255)/*(150, 110, 0, 191)*/);
                        mr.sharedMaterials = new Material[1] { mat };
                        mr.material = mat;
                    }

                    /*
                     * ghost (parent)
                     * >Model Holder
                     * >>Spinner
                     * >>>PickupTransferDebuffOnHit
                     *    - disable this and replace with custom mesh
                     * >>>> .....
                     * >Aura
                     * >>Sphere
                     *    - MeshRenderer/Material/TintColor:0,160,34,255
                     * >>Rim
                     * >StartFX
                     * >>Rim
                     * >>Glow
                     * >>Distortion
                     * >>Flash
                     * >Trail
                     */
                });
            }

            if(exodusProjectilePrefab.TryGetComponent(out ProjectileTransferItem pti))
            {
                SerializablePickupIndex pickupName = new SerializablePickupIndex();
                pickupName.pickupName = this.pickupName;
                pti.pickupName = pickupName;
                pti.maxCapacity = 1; 
                pti.destroyOnGrant = true;
            }
            #region disabling stuff
            if (exodusProjectilePrefab.TryGetComponent(out ProjectileDeployToOwner dto))
            {
                dto.enabled = false;
            }
            if (exodusProjectilePrefab.TryGetComponent(out Deployable deployable))
            {
                deployable.enabled = false;
            }
            if (exodusProjectilePrefab.TryGetComponent(out ProjectileSphereTargetFinder pstf))
            {
                pstf.enabled = false;
            }
            if (exodusProjectilePrefab.TryGetComponent(out ProjectileDirectionalTargetFinder pdtf))
            {
                pdtf.enabled = false;
            }
            if (exodusProjectilePrefab.TryGetComponent(out ProjectileSteerTowardTarget steer))
            {
                steer.enabled = false;
            }
            if (exodusProjectilePrefab.TryGetComponent(out ProjectileTargetComponent ptc))
            {
                ptc.enabled = false;
            }
            #endregion
            if (exodusProjectilePrefab.TryGetComponent(out ProjectileFuse fuse))
            {
                fuse.enabled = true;
                fuse.fuse = 1.33f;
                if (pti != null)
                {
                    fuse.onFuse.RemoveAllListeners();
                    fuse.onFuse.AddPersistentListener(pti.DropItem);
                }
            }
            CharacterController controller = exodusProjectilePrefab.AddComponent<CharacterController>();
            controller.contactOffset = 0.01f;
            controller.radius = 0.1f;
            controller.height = 0.5f;
            controller.slopeLimit = 80f;
            controller.stepOffset = 0.3f;
            controller.skinWidth = 0.08f;
            controller.minMoveDistance = 0.001f;
            controller.detectCollisions = true;
            controller.enableOverlapRecovery = true;
            ProjectileCharacterController pcc = exodusProjectilePrefab.AddComponent<ProjectileCharacterController>();
            pcc.velocity = 10f;

            ContentAddition.AddProjectile(exodusProjectilePrefab);
        }

        public override void Hooks()
        {
            On.RoR2.Projectile.ProjectileTransferItem.DropItem += ProjectileTransferItem_DropItem;
            IL.RoR2.Projectile.ProjectileTransferItem.Start += ProjectileTransferItem_Start;
            GlobalEventManager.onCharacterDeathServer += ExodusOnDeath;

            Stage.onStageStartGlobal += EnableExodus2;
            TeleporterInteraction.onTeleporterFinishGlobal += DisableExodus;
            TeleporterInteraction.onIdleToChargingStateSelected += DisableExodus2;
            TeleporterInteraction.onTeleporterBeginChargingGlobal += EnableExodus;
        }

        private void EnableExodus2(Stage obj)
        {
            canExodusGlobal = true;
        }
        private void EnableExodus(TeleporterInteraction obj)
        {
            canExodusGlobal = true;
        }
        private void DisableExodus(TeleporterInteraction obj)
        {
            canExodusGlobal = false;
        }
        private void DisableExodus2(TeleporterInteraction.BaseTeleporterState obj)
        {
            canExodusGlobal = false;
        }

        private void ExodusOnDeath(DamageReport damageReport)
        {
            CharacterBody victimBody = damageReport.victimBody;
            int count = GetCount(victimBody);
            if (count <= 0)
                return;
            FireExodusProjectile(victimBody, victimBody.inputBank?.aimDirection ?? victimBody.transform.forward);
        }

        private static bool projectileCapacityHookApplied = false;
        private void ProjectileTransferItem_Start(ILContext il)
        {
            ILCursor c = new ILCursor(il);

            bool b = c.TryGotoNext(MoveType.Before,
                x => x.MatchLdfld<ProjectileTransferItem>(nameof(ProjectileTransferItem.maxCapacity)),
                x => x.MatchCallOrCallvirt(typeof(UnityEngine.Mathf).FullName, nameof(UnityEngine.Mathf.Max))
                );
            if(b == false)
            {
                DebugBreakpoint(nameof(ProjectileTransferItem_Start));
                return;
            }
            c.Index++;
            c.Remove();
            c.EmitDelegate<Func<int,int,int>>(UnityEngine.Mathf.Min);
            projectileCapacityHookApplied = true;
        }

        private void ProjectileTransferItem_DropItem(On.RoR2.Projectile.ProjectileTransferItem.orig_DropItem orig, ProjectileTransferItem self)
        {
            orig(self);
            if (NetworkServer.active)
                self.hasGivenItem = true;
        }

        internal static void FireExodusProjectile(CharacterBody sourceBody, Vector3 forward)
        {
            Inventory inventory = sourceBody.inventory;
            if (!inventory)
            {
                return;
            }
            int count = inventory.GetItemCountPermanent(CollectiveExodus.instance.ItemsDef);
            if (count <= 0)
            {
                return;
            }

            CharacterMasterNotificationQueue.CustomOverrideInfo overrideInfo = new CharacterMasterNotificationQueue.CustomOverrideInfo
            {
                descriptionText = exodusLeaveText[UnityEngine.Random.RandomRangeInt(0, exodusLeaveText.Length)]
            };
            CharacterMasterNotificationQueue.SendCustomNotification(sourceBody.master, CollectiveExodus.instance.ItemsDef.itemIndex, overrideInfo);

            forward.y = 0;
            forward = Vector3.Normalize(forward) * -1;
            if(projectileCapacityHookApplied == false)
            {
                FireProjectileInfo fireProjectileInfo = new FireProjectileInfo
                {
                    projectilePrefab = exodusProjectilePrefab,
                    owner = sourceBody.gameObject,
                    target = null,
                    position = sourceBody.corePosition,
                    rotation = Util.QuaternionSafeLookRotation(forward)
                };
                ProjectileManager.instance.FireProjectile(fireProjectileInfo);
                return;
            }
            for(int i = 0; i < count; i++)
            {
                float yawSpread = CollectiveExodus.yawSpread / count;
                Vector3 dir = Util.ApplySpread(
                    forward, 
                    minSpread: 0, 
                    maxSpread: 5, 
                    spreadYawScale: 1, 
                    spreadPitchScale: 0, 
                    bonusYaw: ((float)count / 2f - i) * yawSpread, 
                    bonusPitch: 0
                );

                FireProjectileInfo fireProjectileInfo = new FireProjectileInfo
                {
                    projectilePrefab = exodusProjectilePrefab,
                    owner = sourceBody.gameObject,
                    target = null,
                    position = sourceBody.corePosition,
                    rotation = Util.QuaternionSafeLookRotation(dir)
                };
                ProjectileManager.instance.FireProjectile(fireProjectileInfo);
            }
        }
    }
    public class CollectiveExodusBehavior : BaseItemBodyBehavior
    {
        [ItemDefAssociation(useOnServer = true, useOnClient = false)]
        private static ItemDef GetItemDef() => CollectiveExodus.instance?.ItemsDef ?? null;
        public bool canExodus = true;
        public float exodusCountdown = 0;

        void OnEnable()
        {
            canExodus = Stage.instance.sceneDef.sceneType == SceneType.Stage 
                || Stage.instance.sceneDef.sceneType == SceneType.UntimedStage
                || Stage.instance.sceneDef.sceneType == SceneType.TimedIntermission;
            exodusCountdown = CollectiveExodus.exodusInterval;
        }

        void OnDisable()
        {
            body.SetBuffCount(CollectiveExodus.ExodusHolderBuff.buffIndex, 0);
        }
        public override void OnInventoryRefresh()
        {
            base.OnInventoryRefresh();
            body.SetBuffCount(CollectiveExodus.ExodusHolderBuff.buffIndex, stack);
        }

        private void FixedUpdate()
        {
            if (canExodus == false || CollectiveExodus.canExodusGlobal == false)
                return;

            if(exodusCountdown > 0)
            {
                exodusCountdown -= Time.fixedDeltaTime;
                return;
            }
            exodusCountdown = CollectiveExodus.exodusInterval;
            float chance = ItemBase.GetStackValue(CollectiveExodus.exodusChanceBase, CollectiveExodus.exodusChanceStack, stack);
            if (Util.CheckRoll(chance))
            {
                Debug.LogError("Exodus!!");
                CollectiveExodus.FireExodusProjectile(body, body.inputBank?.aimDirection ?? body.transform.forward);
            }
        }
    }
}
