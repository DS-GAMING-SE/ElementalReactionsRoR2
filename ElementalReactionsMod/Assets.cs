using ElementalReactionsMod.Elements;
using ElementalReactionsMod.Items;
using ElementalReactionsMod.Loadout;
using ElementalReactionsMod.Reactions;
using R2API;
using Rewired.ComponentControls.Effects;
using RoR2;
using RoR2.ContentManagement;
using RoR2.ExpansionManagement;
using RoR2.Projectile;
using RoR2.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using ThreeEyedGames;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Networking;
using UnityEngine.Rendering.PostProcessing;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UI;
using static ElementalReactionsMod.ShaderPropertyKeys;

namespace ElementalReactionsMod
{
    public static class Assets
    {
        public static ExpansionDef elementalReactionExpansionDef;
        public static GameObject elementalReactionManagerPrefab;

        public static GameObject elementLoadoutRowUI;

        public static Material visionMaterial; // Because apparently item displays don't support material addressable paths
        public static Material electroTrailMaterial;
        public static Material darkElectricTrailMaterial;

        public static Material dendroElectricTrailMaterial;

        public static Material genericElementEffectMaterial;

        public static string AddressablesDirectory { get; private set; }
        internal static void LoadAddressables()
        {
            AddressablesDirectory = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(ElementalReactionsPlugin.instance.Info.Location), "Addressables");
            Addressables.LoadContentCatalogAsync(System.IO.Path.Combine(AddressablesDirectory, "catalog.json")).WaitForCompletion();
        }
        public static void Initialize()
        {
            LoadAddressables();

            elementalReactionManagerPrefab = PrefabAPI.CreateEmptyPrefab("ElementalReactionManager");
            elementalReactionManagerPrefab.AddComponent<ElementalReactionManager>();
            AddAkBank(elementalReactionManagerPrefab, RoR2BepInExPack.GameAssetPathsBetter.RoR2_DLC2_FalseSon.FalseSonBody_prefab);
            AddAkBank(elementalReactionManagerPrefab, RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Bandit2.Bandit2Body_prefab);
            AddAkBank(elementalReactionManagerPrefab, RoR2BepInExPack.GameAssetPathsBetter.RoR2_DLC2_Seeker.SeekerBody_prefab);

            elementalReactionExpansionDef = ScriptableObject.CreateInstance<ExpansionDef>();
            elementalReactionExpansionDef.name = "ElementalReactionExpansionDef";
            elementalReactionExpansionDef.nameToken = $"{ElementalReactionsPlugin.PREFIX}EXPANSION_NAME";
            elementalReactionExpansionDef.descriptionToken = $"{ElementalReactionsPlugin.PREFIX}EXPANSION_DESCRIPTION";
            elementalReactionExpansionDef.iconSpriteReference = AssetReferences.expansionIcon;
            elementalReactionExpansionDef.disabledIconSpriteReference = new AssetReferenceT<Sprite>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Common_MiscIcons.texUnlockIcon_png);
            elementalReactionExpansionDef.runBehaviorPrefab = elementalReactionManagerPrefab;
            elementalReactionExpansionDef.requiredEntitlement = null;

            Content.AddExpansionDef(elementalReactionExpansionDef);

            elementalReactionManagerPrefab.AddComponent<ExpansionRequirementComponent>().requiredExpansion = elementalReactionExpansionDef;

            CreateGenericElementEffectMaterial();

            AssetAsyncReferenceManager<GameObject>.LoadAsset(AssetReferences.genericElementActivatedEffect).Completed += x =>
            {
                EffectComponent effect = x.Result.AddComponent<EffectComponent>();
                effect.positionAtReferencedTransform = true;
                effect.parentToReferencedTransform = true;
                effect.applyScale = true;
                VFXAttributes vfx = x.Result.AddComponent<VFXAttributes>();
                vfx.vfxPriority = VFXAttributes.VFXPriority.Medium;
                vfx.vfxIntensity = VFXAttributes.VFXIntensity.Low;
                vfx.DoNotPool = false;
                x.Result.AddComponent<NetworkIdentity>();
                GenericElementEffectComponent component = x.Result.AddComponent<GenericElementEffectComponent>();
                ParticleSystem iconParticle = x.Result.transform.GetChild(0).GetComponent<ParticleSystem>();
                ParticleSystem rayParticle = x.Result.transform.GetChild(1).GetComponent<ParticleSystem>();
                ParticleSystem glowParticle = x.Result.transform.GetChild(2).GetComponent<ParticleSystem>();
                component.icon = x.Result.transform.GetChild(0).GetComponent<ParticleSystemRenderer>();
                component.particlesToRecolor = [iconParticle, rayParticle, glowParticle];
                x.Result.AddComponent<DestroyOnParticleEnd>().trackedParticleSystem = iconParticle;
                var scale = x.Result.AddComponent<ScaleParticleSystemDuration>();
                scale.initialDuration = 0.7f;
                scale.particleSystems = [iconParticle, rayParticle, glowParticle];
                component.particleDuration = scale;
                x.Result.transform.GetChild(1).GetComponent<ParticleSystemRenderer>().sharedMaterial = AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_DLC2_FalseSonBoss.matLunarGazeFireLaser3_mat)).WaitForCompletion();
                x.Result.AddComponent<ParentEffectToItemDisplay>();

                AddNewEffectDef(x.Result);
            };

            AssetAsyncReferenceManager<GameObject>.LoadAsset(AssetReferences.genericElementOrbEffect).Completed += x =>
            {
                EffectComponent effect = x.Result.AddComponent<EffectComponent>();
                effect.positionAtReferencedTransform = false;
                effect.parentToReferencedTransform = false;
                VFXAttributes vfx = x.Result.AddComponent<VFXAttributes>();
                vfx.vfxPriority = VFXAttributes.VFXPriority.Medium;
                vfx.vfxIntensity = VFXAttributes.VFXIntensity.Low;
                vfx.DoNotPool = false;

                RoR2.Orbs.OrbEffect orb = x.Result.AddComponent<RoR2.Orbs.OrbEffect>();
                orb.startVelocity1 = new Vector3(-30, -7f, -30f);
                orb.startVelocity2 = new Vector3(30, 7f, 30f);
                orb.movementCurve = AnimationCurve.Linear(0, 0, 1, 1);
                orb.endEffect = AssetAsyncReferenceManager<GameObject>.LoadAsset(new AssetReferenceT<GameObject>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Treebot.OmniImpactVFXSlashSyringe_prefab)).WaitForCompletion();

                x.Result.AddComponent<NetworkIdentity>();
                var wideGlow = x.Result.transform.GetChild(0).GetComponent<ParticleSystem>();
                wideGlow.GetComponent<ParticleSystemRenderer>().sharedMaterial = AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Common_VFX.matWideGlow_mat)).WaitForCompletion();
                GenericElementEffectComponent component = x.Result.AddComponent<GenericElementEffectComponent>();
                component.trailsToRecolor = [x.Result.transform.GetChild(1).GetComponent<TrailRenderer>()];
                component.particlesToRecolor = [wideGlow, x.Result.transform.GetChild(2).GetComponent<ParticleSystem>()];

                AddNewEffectDef(x.Result);
            };

            AssetAsyncReferenceManager<GameObject>.LoadAsset(AssetReferences.elementEnvironmentScreenEffect).Completed += x =>
            {
                Mesh donut = AssetAsyncReferenceManager<Mesh>.LoadAsset(new AssetReferenceT<Mesh>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Common_VFX.mdlVFXDonut1_fbx_donut1Mesh_)).WaitForCompletion();
                Material stars = new Material(AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_DLC1_Common_VFX.matOmniHitspark1GenericAdditive_mat)).WaitForCompletion());
                Texture mask = AssetAsyncReferenceManager<Texture>.LoadAsset(new AssetReferenceT<Texture>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Common_VFX_ParticleMasks.texGlowPaintMask_png)).WaitForCompletion();
                stars.SetTexture(mainTexKey, mask);
                stars.SetTextureOffset(mainTexKey, new Vector2(0.1f, 0.1f));
                stars.SetColor(tintColorKey, Color.white);
                stars.SetTexture(cloud1TexKey, AssetAsyncReferenceManager<Texture>.LoadAsset(new AssetReferenceT<Texture>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Nullifier.texNullifierSkySparse_png)).WaitForCompletion());
                stars.SetTextureScale(cloud1TexKey, new Vector2(6f, 0.7f));
                stars.SetVector("_CutoffScroll", new Vector4(0, 2f, 0, 0f));
                stars.SetInt("_ZTest", 0);
                stars.EnableKeyword("USE_CLOUDS");
                stars.SetFloat(boostKey, 2f);
                Material largeLines = new Material(AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_DLC2_Items_SpeedBoostPickup.matSpeedBoostPickupTraill_mat)).WaitForCompletion());
                largeLines.SetTexture(mainTexKey, mask);
                largeLines.SetTextureScale(mainTexKey, new Vector2(1f, 1f));
                largeLines.SetTextureOffset(mainTexKey, new Vector2(0.25f, 0f));
                largeLines.SetColor(tintColorKey, Color.white);
                largeLines.SetTexture(cloud1TexKey, AssetAsyncReferenceManager<Texture>.LoadAsset(new AssetReferenceT<Texture>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_DLC2_Items_SpeedBoostPickup.texNegateAttackTrail_png)).WaitForCompletion());
                largeLines.SetTextureScale(cloud1TexKey, new Vector2(2f, 4f));
                largeLines.SetVector("_CutoffScroll", new Vector4(5f, 10f, -20f, 4f));
                largeLines.SetInt("_ZTest", 0);
                largeLines.SetFloat(alphaBoostKey, 0.12f);
                largeLines.DisableKeyword("DISABLEREMAP"); // THIS motherfucker breaks the fading away effect. TOOK ME LIKE A WEEK TO FIND THIS SHIT

                var left = x.Result.transform.GetChild(0);
                var right = x.Result.transform.GetChild(1);

                var controller = x.Result.AddComponent<Environment.ElementalEnvironmentScreenEffect>();
                controller.halfL = left.GetComponent<MeshRenderer>();
                controller.halfR = right.GetComponent<MeshRenderer>();

                controller.halfL.sharedMaterials = [stars, largeLines];
                left.GetComponent<MeshFilter>().sharedMesh = donut;

                controller.halfR.sharedMaterials = [stars, largeLines];
                right.GetComponent<MeshFilter>().sharedMesh = donut;
            };

            #region Reactions
            Texture electroRamp = AssetAsyncReferenceManager<Texture>.LoadAsset(new AssetReferenceT<Texture>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Common_ColorRamps.texRampTeslaCoil_png)).WaitForCompletion();

            Mesh ringMesh = AssetAsyncReferenceManager<Mesh>.LoadAsset(new AssetReferenceT<Mesh>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Common_VFX.mdlVFXDonut2_fbx_donut2Mesh_)).WaitForCompletion();
            electroTrailMaterial = new Material(AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_DLC2_FalseSonBoss.matPrimeDevastatorChargeVFX2_mat)).WaitForCompletion());
            electroTrailMaterial.SetTexture(remapTexKey, electroRamp);
            electroTrailMaterial.SetFloat(boostKey, 2f);

            darkElectricTrailMaterial = new Material(electroTrailMaterial);
            darkElectricTrailMaterial.SetColor(tintColorKey, Color.black);
            darkElectricTrailMaterial.SetInt("_DstBlend", 10);

            Texture dendroRampTex = AssetAsyncReferenceManager<Texture>.LoadAsset(new AssetReferenceT<Texture>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Common_ColorRamps.texRampOrbitalLaser_png)).WaitForCompletion();
            dendroElectricTrailMaterial = new Material(electroTrailMaterial);
            dendroElectricTrailMaterial.SetTexture(remapTexKey, dendroRampTex);
            dendroElectricTrailMaterial.SetColor(tintColorKey, new Color(0.5f, 1f, 0f));
            dendroElectricTrailMaterial.SetFloat(boostKey, 4f);

            Material distortionFaded = AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Common_VFX.matDistortionFaded_mat)).WaitForCompletion();

            Material dendroLeafMat = AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_DLC2_Seeker.matSeekerLotus_mat_bfd003ca)).WaitForCompletion();
            dendroLeafMat.SetColor(tintColorKey, Color.white);
            Material bloomCoreExplosionMat = new Material(AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Common_VFX.matOmniRing1Generic_mat)).WaitForCompletion());
            bloomCoreExplosionMat.SetTexture(mainTexKey, AssetAsyncReferenceManager<Texture>.LoadAsset(AssetReferences.bloomTransparent).WaitForCompletion());
            bloomCoreExplosionMat.SetTexture(remapTexKey, dendroRampTex);
            bloomCoreExplosionMat.SetFloat(alphaBoostKey, 1f);
            bloomCoreExplosionMat.SetFloat(boostKey, 1f);
            bloomCoreExplosionMat.SetInt("_SrcBlend", 5);
            bloomCoreExplosionMat.SetInt("_DstBlend", 1);

            Material genericRingMat = new Material(AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_BFG.matBeamSphereBeam_mat)).WaitForCompletion());
            genericRingMat.SetColor(tintColorKey, new Color(0.7f, 0.7f, 0.7f));
            genericRingMat.SetTexture(remapTexKey, AssetAsyncReferenceManager<Texture>.LoadAsset(new AssetReferenceT<Texture>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Common_ColorRamps.texRampTritone_png)).WaitForCompletion());
            genericRingMat.SetFloat(alphaBoostKey, 2f);
            genericRingMat.EnableKeyword("VERTEXCOLOR");
            genericRingMat.SetVector("_CutoffScroll", new Vector4(25, 0, -10, 0));

            AssetAsyncReferenceManager<GameObject>.LoadAsset(AssetReferences.electroChargeTempVisualEffect).Completed += x =>
            {
                VFXAttributes vfx = x.Result.AddComponent<VFXAttributes>();
                vfx.vfxPriority = VFXAttributes.VFXPriority.Medium;
                vfx.vfxIntensity = VFXAttributes.VFXIntensity.Low;
                vfx.DoNotPool = false;
                var vfxContainer = x.Result.transform.GetChild(0);
                vfxContainer.GetComponent<ParticleSystemRenderer>().trailMaterial = electroTrailMaterial;
                vfxContainer.GetChild(0).GetComponent<ParticleSystemRenderer>().trailMaterial = darkElectricTrailMaterial;
                var destroyOnTimer = x.Result.AddComponent<DestroyOnTimer>();
                destroyOnTimer.duration = 0.25f;
                TemporaryVisualEffect tempVisualEffect = x.Result.AddComponent<TemporaryVisualEffect>();
                tempVisualEffect.exitComponents = [destroyOnTimer];
                tempVisualEffect.visualTransform = vfxContainer;

                TempVisualEffectAPI.AddTemporaryVisualEffect(x.Result, (body) => { return body.HasBuff(Buffs.electroChargeBuff); });
            };
            AssetAsyncReferenceManager<GameObject>.LoadAsset(AssetReferences.quickenTempVisualEffect).Completed += x =>
            {
                VFXAttributes vfx = x.Result.AddComponent<VFXAttributes>();
                vfx.vfxPriority = VFXAttributes.VFXPriority.Medium;
                vfx.vfxIntensity = VFXAttributes.VFXIntensity.Low;
                vfx.DoNotPool = false;
                var vfxContainer = x.Result.transform.GetChild(0);
                vfxContainer.GetComponent<ParticleSystemRenderer>().trailMaterial = dendroElectricTrailMaterial;
                vfxContainer.GetChild(0).GetComponent<ParticleSystemRenderer>().trailMaterial = darkElectricTrailMaterial;
                var destroyOnTimer = x.Result.AddComponent<DestroyOnTimer>();
                destroyOnTimer.duration = 0.25f;
                TemporaryVisualEffect tempVisualEffect = x.Result.AddComponent<TemporaryVisualEffect>();
                tempVisualEffect.exitComponents = [destroyOnTimer];
                tempVisualEffect.visualTransform = vfxContainer;

                TempVisualEffectAPI.AddTemporaryVisualEffect(x.Result, (body) => { return body.HasBuff(Buffs.quickenBuff); });
            };

            AssetAsyncReferenceManager<GameObject>.LoadAsset(AssetReferences.overloadEffect).Completed += x =>
            {
                EffectComponent effect = x.Result.AddComponent<EffectComponent>();
                effect.positionAtReferencedTransform = true;
                effect.parentToReferencedTransform = false;
                VFXAttributes vfx = x.Result.AddComponent<VFXAttributes>();
                vfx.vfxPriority = VFXAttributes.VFXPriority.Always;
                vfx.vfxIntensity = VFXAttributes.VFXIntensity.Medium;
                vfx.DoNotPool = false;
                ShakeEmitter shakeEmitter = x.Result.AddComponent<ShakeEmitter>();
                shakeEmitter.amplitudeTimeDecay = true;
                shakeEmitter.duration = 0.2f;
                shakeEmitter.radius = 45f;
                shakeEmitter.scaleShakeRadiusWithLocalScale = false;

                shakeEmitter.wave = new Wave
                {
                    amplitude = 0.7f,
                    frequency = 30f,
                    cycleOffset = 0f
                };
                x.Result.AddComponent<NetworkIdentity>();
                ParticleSystemRenderer ringParticleRenderer = x.Result.transform.Find("OverloadRing").GetComponent<ParticleSystemRenderer>();
                ringParticleRenderer.mesh = AssetAsyncReferenceManager<Mesh>.LoadAsset(new AssetReferenceT<Mesh>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Common_VFX.mdlVFXDonut1_fbx_donut1Mesh_)).WaitForCompletion();
                AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_DLC3_SolusAmalgamator.matSolusAmalgamatorTrackingBombRing_mat)).Completed += y =>
                {
                    Material ringMat = new Material(y.Result);
                    ringMat.SetTexture(remapTexKey, electroRamp);
                    ringParticleRenderer.sharedMaterial = ringMat;
                };
                var flash = AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Common_VFX.matTracerBright_mat)).WaitForCompletion();
                x.Result.transform.Find("OverloadSmallFlash").GetComponent<ParticleSystemRenderer>().sharedMaterial = flash;
                x.Result.transform.Find("OverloadFlash").GetComponent<ParticleSystemRenderer>().sharedMaterial = flash;
                x.Result.transform.Find("OverloadSparks").GetComponent<ParticleSystemRenderer>().sharedMaterial = flash;
                x.Result.transform.Find("OverloadDistortion").GetComponent<ParticleSystemRenderer>().sharedMaterial = distortionFaded;
                x.Result.transform.Find("OverloadElectricity").GetComponent<ParticleSystemRenderer>().trailMaterial = electroTrailMaterial;
                x.Result.transform.Find("OverloadElectricityDark").GetComponent<ParticleSystemRenderer>().trailMaterial = darkElectricTrailMaterial;
                x.Result.transform.Find("OverloadFire").GetComponent<ParticleSystemRenderer>().sharedMaterial = AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Gravekeeper.matOmniExplosion1ArchWisp_mat)).WaitForCompletion();
                var light = x.Result.transform.Find("OverloadLight");
                vfx.optionalLights = [light.GetComponent<Light>()];
                var lightCurve = light.gameObject.AddComponent<LightIntensityCurve>();
                lightCurve.timeMax = 0.4f;
                lightCurve.curve = AnimationCurve.EaseInOut(0, 1, 1, 0);
                x.Result.AddComponent<DestroyOnTimer>().duration = 0.7f;

                AddNewEffectDef(x.Result, "Play_FalseSon_MeridianWill_Lightning_Initial");
            };

            AssetAsyncReferenceManager<GameObject>.LoadAsset(AssetReferences.superconductEffect).Completed += x =>
            {
                EffectComponent effect = x.Result.AddComponent<EffectComponent>();
                effect.positionAtReferencedTransform = true;
                effect.parentToReferencedTransform = false;
                VFXAttributes vfx = x.Result.AddComponent<VFXAttributes>();
                vfx.vfxPriority = VFXAttributes.VFXPriority.Always;
                vfx.vfxIntensity = VFXAttributes.VFXIntensity.Medium;
                vfx.DoNotPool = false;
                x.Result.AddComponent<NetworkIdentity>();
                x.Result.AddComponent<DestroyOnTimer>().duration = 0.7f;

                x.Result.transform.Find("SuperconductSphere").GetComponent<ParticleSystemRenderer>().sharedMaterial = AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_EliteIce.matAffixWhiteSphereIndicator_mat)).WaitForCompletion();
                x.Result.transform.Find("SuperconductMist").GetComponent<ParticleSystemRenderer>().sharedMaterial = AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_DLC2_Chef.matChefSecondaryFrostVFX_mat)).WaitForCompletion();
                x.Result.transform.Find("SuperconductSnowflakes").GetComponent<ParticleSystemRenderer>().sharedMaterial = AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_DLC2_Chef.matChefSecondarySnowflakeVFX_mat)).WaitForCompletion();

                AddNewEffectDef(x.Result, "Play_freezeDrone_impact");
            };
            AssetAsyncReferenceManager<GameObject>.LoadAsset(AssetReferences.superconductTempVisualEffect).Completed += x =>
            {
                VFXAttributes vfx = x.Result.AddComponent<VFXAttributes>();
                vfx.vfxPriority = VFXAttributes.VFXPriority.Medium;
                vfx.vfxIntensity = VFXAttributes.VFXIntensity.Low;
                vfx.DoNotPool = false;
                var vfxContainer = x.Result.transform.GetChild(0);
                vfxContainer.GetComponent<ParticleSystemRenderer>().sharedMaterial = AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_DLC2_Chef.matChefSecondaryFrostVFX_mat)).WaitForCompletion();
                var destroyOnTimer = x.Result.AddComponent<DestroyOnTimer>();
                destroyOnTimer.duration = 0.6f;
                TemporaryVisualEffect tempVisualEffect = x.Result.AddComponent<TemporaryVisualEffect>();
                tempVisualEffect.exitComponents = [destroyOnTimer];
                tempVisualEffect.visualTransform = vfxContainer;

                TempVisualEffectAPI.AddTemporaryVisualEffect(x.Result, (body) => { return body.HasBuff(Buffs.superconductBuff); });
            };

            AssetAsyncReferenceManager<GameObject>.LoadAsset(AssetReferences.swirlEffect).Completed += x =>
            {
                EffectComponent effect = x.Result.AddComponent<EffectComponent>();
                effect.positionAtReferencedTransform = true;
                effect.parentToReferencedTransform = false;
                VFXAttributes vfx = x.Result.AddComponent<VFXAttributes>();
                vfx.vfxPriority = VFXAttributes.VFXPriority.Always;
                vfx.vfxIntensity = VFXAttributes.VFXIntensity.Low;
                vfx.DoNotPool = false;
                x.Result.AddComponent<NetworkIdentity>();
                GenericElementEffectComponent component = x.Result.AddComponent<GenericElementEffectComponent>();
                ParticleSystemRenderer swirlRingParticleRenderer = x.Result.transform.GetChild(0).GetComponent<ParticleSystemRenderer>();
                component.particlesToRecolor = [swirlRingParticleRenderer.GetComponent<ParticleSystem>()];
                swirlRingParticleRenderer.mesh = ringMesh;
                swirlRingParticleRenderer.sharedMaterial = genericRingMat;
                x.Result.AddComponent<DestroyOnTimer>().duration = 0.4f;

                AddNewEffectDef(x.Result, "Play_bandit2_shift_exit");
            };

            AssetAsyncReferenceManager<Material>.LoadAsset(AssetReferences.bloomMaterial).Completed += x =>
            {
                x.Result.SetHopooMaterial();
                AssetAsyncReferenceManager<Texture>.LoadAsset(AssetReferences.bloomFresnelMask).Completed += y =>
                {
                    x.Result.SetTexture("_FresnelMask", y.Result);
                };
                x.Result.SetTexture("_FresnelRamp", dendroRampTex);
                x.Result.EnableKeyword("FRESNEL_EMISSION");
                x.Result.SetFloat("_FresnelBoost", 7f);
                x.Result.SetFloat("_FresnelPower", 1.6f);
                x.Result.SetEmission(0.25f);
            };

            AssetAsyncReferenceManager<GameObject>.LoadAsset(new AssetReferenceT<GameObject>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Common_VFX.HealthOrbEffect_prefab)).Completed += x =>
            {
                ElementalReactionManager.bloomSpawnOrb = PrefabAPI.InstantiateClone(x.Result, "BloomSpawnOrbEffect");
                ElementalReactionManager.bloomSpawnOrb.AddComponent<Orbs.OrbEffectTargetPosition>();
                ElementalReactionManager.bloomSpawnOrb.AddComponent<NetworkIdentity>();
                GameObject.Destroy(ElementalReactionManager.bloomSpawnOrb.GetComponent<AkEvent>());
                GameObject.Destroy(ElementalReactionManager.bloomSpawnOrb.GetComponent<AkGameObj>());

                AddNewEffectDef(ElementalReactionManager.bloomSpawnOrb);
            };
            AssetAsyncReferenceManager<GameObject>.LoadAsset(AssetReferences.bloomObject).Completed += x =>
            {
                x.Result.AddComponent<NetworkIdentity>();
                var characterBody = x.Result.AddComponent<CharacterBody>();
                characterBody.baseNameToken = $"{ElementalReactionsPlugin.PREFIX}REACTION_BLOOM_OBJECT_NAME";
                characterBody.bodyFlags = CharacterBody.BodyFlags.Masterless | CharacterBody.BodyFlags.HasBackstabImmunity;
                AssetAsyncReferenceManager<Sprite>.LoadAsset(AssetReferences.bloomIcon).Completed += x =>
                {
                    characterBody.portraitIcon = x.Result.texture;
                };
                var healthComponent = x.Result.AddComponent<HealthComponent>();
                healthComponent.dontShowHealthbar = true;
                healthComponent.body = characterBody;
                characterBody.baseMaxHealth = 1f;
                characterBody.healthComponent = healthComponent;
                x.Result.AddComponent<PseudoCharacterMotor>();
                var model = x.Result.transform.GetChild(0).gameObject.AddComponent<HurtBoxGroup>();
                var modelLocator = x.Result.AddComponent<ModelLocator>();
                modelLocator.modelTransform = model.transform;
                modelLocator.dontDetatchFromParent = true;
                model.mainHurtBox = model.transform.GetChild(0).GetChild(0).GetChild(0).gameObject.AddComponent<HurtBox>();
                model.hurtBoxes = [model.mainHurtBox];
                model.mainHurtBox.healthComponent = healthComponent;
                model.mainHurtBox.isBullseye = true;
                var rotate = model.transform.GetChild(0).GetChild(0).gameObject.AddComponent<RotateItem>();
                rotate.spinSpeed = 80f;
                var startScaleCurve = rotate.gameObject.AddComponent<ObjectScaleCurve>();
                startScaleCurve.timeMax = 0.2f;
                startScaleCurve.overallCurve = AnimationCurve.EaseInOut(0f, 0.3f, 1f, 1f);
                startScaleCurve.useOverallCurveOnly = true;
                startScaleCurve.transform.Find("BloomStartDistortion").GetComponent<ParticleSystemRenderer>().sharedMaterial = distortionFaded;
                var specialObjectAttributes = x.Result.AddComponent<SpecialObjectAttributes>();
                specialObjectAttributes.grabbable = true;
                specialObjectAttributes.massOverride = 0;
                specialObjectAttributes.hullClassification = HullClassification.Human;
                specialObjectAttributes.orientToFloor = true;
                x.Result.AddComponent<BloomController>();
                x.Result.AddComponent<Deployable>();
                x.Result.AddComponent<ForceFriendlyFire>();
                x.Result.AddComponent<ProjectileController>().cannotBeDeleted = true;
                x.Result.AddComponent<ProjectileDamage>();
                x.Result.AddComponent<ProjectileDeployToOwner>().deployableSlot = ElementalReactionManager.bloomDeployableSlot;

                Content.AddProjectilePrefab(x.Result);
            };
            AssetAsyncReferenceManager<GameObject>.LoadAsset(AssetReferences.bloomExplosion).Completed += x =>
            {
                EffectComponent effect = x.Result.AddComponent<EffectComponent>();
                effect.positionAtReferencedTransform = true;
                effect.parentToReferencedTransform = false;
                VFXAttributes vfx = x.Result.AddComponent<VFXAttributes>();
                vfx.vfxPriority = VFXAttributes.VFXPriority.Always;
                vfx.vfxIntensity = VFXAttributes.VFXIntensity.Medium;
                vfx.DoNotPool = false;
                ShakeEmitter shakeEmitter = x.Result.AddComponent<ShakeEmitter>();
                shakeEmitter.amplitudeTimeDecay = true;
                shakeEmitter.duration = 0.2f;
                shakeEmitter.radius = 55f;
                shakeEmitter.scaleShakeRadiusWithLocalScale = false;

                shakeEmitter.wave = new Wave
                {
                    amplitude = 0.35f,
                    frequency = 30f,
                    cycleOffset = 0f
                };
                x.Result.AddComponent<NetworkIdentity>();
                ParticleSystemRenderer ringParticleRenderer = x.Result.transform.Find("BloomRing").GetComponent<ParticleSystemRenderer>();
                ringParticleRenderer.mesh = ringMesh;
                Material bloomRingMat = new Material(AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_BFG.matBeamSphereBeam_mat)).WaitForCompletion());
                bloomRingMat.SetTexture(remapTexKey, dendroRampTex);
                bloomRingMat.SetVector("_CutoffScroll", new Vector4(40, 0, -20, 0));
                ringParticleRenderer.sharedMaterial = bloomRingMat;
                AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_DLC1_EliteEarth.matAffixEarthSphereIndicator_mat)).Completed += y =>
                {
                    Material bloomSphereMat = new Material(y.Result);
                    bloomSphereMat.SetTexture(remapTexKey, dendroRampTex);
                    bloomSphereMat.SetFloat("_SrcBlendFloat", 1);
                    bloomSphereMat.SetFloat("_DstBlendFloat", 1);
                    x.Result.transform.Find("BloomSphere").GetComponent<ParticleSystemRenderer>().sharedMaterial = bloomSphereMat;
                };
                x.Result.transform.Find("BloomExplosionCore").GetComponent<ParticleSystemRenderer>().sharedMaterial = bloomCoreExplosionMat;
                var flash = AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Common_VFX.matTracerBright_mat)).WaitForCompletion();
                x.Result.transform.Find("BloomSparks").GetComponent<ParticleSystemRenderer>().sharedMaterial = flash;
                x.Result.transform.Find("BloomPetals").GetComponent<ParticleSystemRenderer>().sharedMaterial = dendroLeafMat;
                var light = x.Result.transform.Find("Light");
                vfx.optionalLights = [light.GetComponent<Light>()];
                var lightCurve = light.gameObject.AddComponent<LightIntensityCurve>();
                lightCurve.timeMax = 0.3f;
                lightCurve.curve = AnimationCurve.EaseInOut(0, 1, 1, 0);
                x.Result.AddComponent<DestroyOnTimer>().duration = 1f;

                AddNewEffectDef(x.Result, "Play_seeker_skill1_impact");
            };
            AssetAsyncReferenceManager<GameObject>.LoadAsset(AssetReferences.burgeonExplosion).Completed += x =>
            {
                EffectComponent effect = x.Result.AddComponent<EffectComponent>();
                effect.positionAtReferencedTransform = true;
                effect.parentToReferencedTransform = false;
                VFXAttributes vfx = x.Result.AddComponent<VFXAttributes>();
                vfx.vfxPriority = VFXAttributes.VFXPriority.Always;
                vfx.vfxIntensity = VFXAttributes.VFXIntensity.Medium;
                vfx.DoNotPool = false;
                ShakeEmitter shakeEmitter = x.Result.AddComponent<ShakeEmitter>();
                shakeEmitter.amplitudeTimeDecay = true;
                shakeEmitter.duration = 0.25f;
                shakeEmitter.radius = 55f;
                shakeEmitter.scaleShakeRadiusWithLocalScale = false;

                shakeEmitter.wave = new Wave
                {
                    amplitude = 0.55f,
                    frequency = 30f,
                    cycleOffset = 0f
                };
                x.Result.AddComponent<NetworkIdentity>();
                Texture burgeonRamp = AssetAsyncReferenceManager<Texture>.LoadAsset(new AssetReferenceT<Texture>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Common_ColorRamps.texRampWilloWispExplosion2_png)).WaitForCompletion();
                ParticleSystemRenderer ringParticleRenderer = x.Result.transform.Find("BloomRing").GetComponent<ParticleSystemRenderer>();
                ringParticleRenderer.mesh = ringMesh;
                Material bloomRingMat = new Material(AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_BFG.matBeamSphereBeam_mat)).WaitForCompletion());
                bloomRingMat.SetTexture(remapTexKey, burgeonRamp);
                bloomRingMat.SetInt("_SrcBlend", 5);
                bloomRingMat.SetVector("_CutoffScroll", new Vector4(55, 0, -25, 0));
                ringParticleRenderer.sharedMaterial = bloomRingMat;
                AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_BurnNearby.matHelfireRangeIndicator_mat)).Completed += y =>
                {
                    Material bloomSphereMat = new Material(y.Result);
                    bloomSphereMat.SetTexture(remapTexKey, burgeonRamp);
                    bloomSphereMat.SetFloat("_SrcBlendFloat", 5);
                    bloomSphereMat.SetFloat("_DstBlendFloat", 1);
                    x.Result.transform.Find("BloomSphere").GetComponent<ParticleSystemRenderer>().sharedMaterial = bloomSphereMat;
                };
                Material burgeonCoreExplosion = new Material(bloomCoreExplosionMat);
                burgeonCoreExplosion.SetTexture(remapTexKey, burgeonRamp);
                x.Result.transform.Find("BloomExplosionCore").GetComponent<ParticleSystemRenderer>().sharedMaterial = burgeonCoreExplosion;
                var flash = AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Common_VFX.matTracerBright_mat)).WaitForCompletion();
                x.Result.transform.Find("BloomSparks").GetComponent<ParticleSystemRenderer>().sharedMaterial = flash;
                x.Result.transform.Find("BloomPetals").GetComponent<ParticleSystemRenderer>().sharedMaterial = dendroLeafMat;
                var light = x.Result.transform.Find("Light");
                vfx.optionalLights = [light.GetComponent<Light>()];
                var lightCurve = light.gameObject.AddComponent<LightIntensityCurve>();
                lightCurve.timeMax = 0.35f;
                lightCurve.curve = AnimationCurve.EaseInOut(0, 1, 1, 0);
                x.Result.AddComponent<DestroyOnTimer>().duration = 1f;

                AddNewEffectDef(x.Result, "Play_seeker_skill1_impact");
            };
            AssetAsyncReferenceManager<GameObject>.LoadAsset(AssetReferences.hyperbloomOrb).Completed += x =>
            {
                EffectComponent effect = x.Result.AddComponent<EffectComponent>();
                effect.positionAtReferencedTransform = false;
                effect.parentToReferencedTransform = false;
                VFXAttributes vfx = x.Result.AddComponent<VFXAttributes>();
                vfx.vfxPriority = VFXAttributes.VFXPriority.Always;
                vfx.vfxIntensity = VFXAttributes.VFXIntensity.Low;
                vfx.DoNotPool = false;
                RoR2.Orbs.OrbEffect orb = x.Result.AddComponent<RoR2.Orbs.OrbEffect>();
                orb.startVelocity1 = new Vector3(-3, 20f, -3f);
                orb.startVelocity2 = new Vector3(3, 25f, 3f);
                orb.movementCurve = AnimationCurve.Linear(0, 0, 1, 1);
                orb.endEffect = AssetAsyncReferenceManager<GameObject>.LoadAsset(new AssetReferenceT<GameObject>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Treebot.OmniImpactVFXSlashSyringe_prefab)).WaitForCompletion();
                orb.endEffectScale = 1.5f;

                x.Result.AddComponent<NetworkIdentity>();
                var core = x.Result.transform.Find("HyperbloomOrbCoreBillboard");
                core.GetComponent<MeshRenderer>().sharedMaterial = AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Common_VFX.matTracerBright_mat)).WaitForCompletion();
                core.gameObject.AddComponent<Billboard>();
                var leafContainer = x.Result.transform.Find("HyperbloomOrbCoreLeafContainer");
                var rotate = leafContainer.gameObject.AddComponent<RotateAroundAxis>();
                rotate.relativeTo = Space.Self;
                rotate.rotateAroundAxis = RotateAroundAxis.RotationAxis.Z;
                rotate.fastRotationSpeed = 240f;
                rotate.speed = RotateAroundAxis.Speed.Fast;
                Material greenLeaf = new(dendroLeafMat);
                greenLeaf.SetColor(tintColorKey, new Color(0.1f, 0.6f, 0f));
                leafContainer.GetChild(0).GetChild(0).GetComponent<MeshRenderer>().sharedMaterial = greenLeaf;
                leafContainer.GetChild(1).GetChild(0).GetComponent<MeshRenderer>().sharedMaterial = greenLeaf;
                leafContainer.GetChild(2).GetChild(0).GetComponent<MeshRenderer>().sharedMaterial = greenLeaf;
                AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_DLC1_EliteEarth.matAffixEarthTrailBloblets_mat)).Completed += y =>
                {
                    x.Result.transform.Find("HyperbloomOrbTrailOuter").GetComponent<TrailRenderer>().sharedMaterial = y.Result;
                };

                AddNewEffectDef(x.Result);
            };

            AssetAsyncReferenceManager<GameObject>.LoadAsset(AssetReferences.crystallizeSpawnOrbEffect).Completed += x =>
            {
                EffectComponent effect = x.Result.AddComponent<EffectComponent>();
                effect.positionAtReferencedTransform = false;
                effect.parentToReferencedTransform = false;
                VFXAttributes vfx = x.Result.AddComponent<VFXAttributes>();
                vfx.vfxPriority = VFXAttributes.VFXPriority.Always;
                vfx.vfxIntensity = VFXAttributes.VFXIntensity.Low;
                vfx.DoNotPool = false;
                RoR2.Orbs.OrbEffect orb = x.Result.AddComponent<RoR2.Orbs.OrbEffect>();
                orb.startVelocity1 = new Vector3(-3, 20f, -3f);
                orb.startVelocity2 = new Vector3(3, 25f, 3f);
                orb.movementCurve = AnimationCurve.Linear(0, 0, 1, 1);
                AddNewEffectDef(x.Result);
            };
            AssetAsyncReferenceManager<GameObject>.LoadAsset(AssetReferences.crystallizePickup).Completed += x =>
            {
                x.Result.AddComponent<NetworkIdentity>();
                var teamFilter = x.Result.AddComponent<TeamFilter>();
                teamFilter.defaultTeam = TeamIndex.Player;
                x.Result.AddComponent<DestroyOnTimer>().duration = 10;
                var networkTransform = x.Result.AddComponent<ProjectileNetworkTransform>();
                networkTransform.interpolationFactor = 2f;
                networkTransform.positionTransmitInterval = 0.066666f;
                var gravitate = x.Result.transform.Find("GravitationController").gameObject.AddComponent<GravitatePickup>();
                gravitate.rigidbody = x.Result.GetComponent<Rigidbody>();
                gravitate.maxSpeed = 40f;
                gravitate.acceleration = 5;
                gravitate.teamFilter = teamFilter;
                gravitate.gravitateAtFullHealth = true;
                var vfxParent = x.Result.transform.GetChild(0);
                var model = vfxParent.GetChild(0).gameObject;
                var crystallizeRings = model.transform.Find("CrystallizeRings");
                var startVFX = model.transform.Find("CrystallizeStartGlow");
                startVFX.Find("CrystallizeStartDistortion").GetComponent<ParticleSystemRenderer>().sharedMaterial = distortionFaded;
                AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Common_VFX.matOmniRing1Generic_mat)).Completed += x =>
                {
                    crystallizeRings.GetComponent<ParticleSystemRenderer>().sharedMaterial = x.Result;
                    startVFX.Find("CrystallizeStartRing").GetComponent<ParticleSystemRenderer>().sharedMaterial = x.Result;
                };
                model.transform.Find("CrystallizeRays").GetComponent<ParticleSystemRenderer>().sharedMaterial = AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_DLC2_FalseSonBoss.matLunarGazeFireLaser3_mat)).WaitForCompletion();
                model.gameObject.AddComponent<RotateItem>().spinSpeed = 120f;
                var controller = x.Result.transform.Find("PickupTrigger").gameObject.AddComponent<CrystallizeController>();
                controller.teamFilter = teamFilter;
                controller.baseGameObject = x.Result;
                controller.gravitateCollider = gravitate.GetComponent<SphereCollider>();
                controller.teamRecolorParticle = [crystallizeRings.GetComponent<ParticleSystem>(), startVFX.Find("CrystallizeStartRing").GetComponent<ParticleSystem>()];
                x.Result.AddComponent<Deployable>();
                //x.Result.AddComponent<ElementalReactionPooledObject>().gravitatePickup = gravitate;

                AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_DLC2_Elites_EliteAurelionite.matEliteAurelioniteAffixDisplay_mat)).Completed += x =>
                {
                    Material crystallizeMat = new Material(x.Result);
                    crystallizeMat.SetNormal(0.1f);
                    AssetAsyncReferenceManager<Texture>.LoadAsset(new AssetReferenceT<Texture>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Common_ColorRamps.texRampGrandparent_png)).Completed += y =>
                    {
                        crystallizeMat.SetTexture("_FresnelRamp", y.Result);
                    };
                    crystallizeMat.EnableKeyword("FRESNEL_EMISSION");
                    crystallizeMat.SetFloat("_FresnelBoost", 20f);
                    crystallizeMat.SetFloat("_FresnelPower", 1.5f);

                    model.GetComponent<MeshRenderer>().sharedMaterial = crystallizeMat;
                };

                Content.AddNetworkedObjectPrefab(x.Result);
            };
            #endregion

            #region Items
            visionMaterial = Addressables.LoadAssetAsync<Material>(AssetReferences.visionHolderMaterial).WaitForCompletion();
            visionMaterial.SetHopooMaterial().Specular(0.4f, 3f, false);
            visionMaterial.SetNormal(1.3f);
            visionMaterial.SetFloat("_RampInfo", 1);
            Material glassVFXMat = new Material(AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Common_VFX.matShatteredGlass_mat)).WaitForCompletion());
            glassVFXMat.SetTexture(mainTexKey, AssetAsyncReferenceManager<Texture>.LoadAsset(AssetReferences.glassVFXTexture).WaitForCompletion());
            glassVFXMat.SetTextureScale(mainTexKey, Vector2.one);
            glassVFXMat.SetTexture(remapTexKey, AssetAsyncReferenceManager<Texture>.LoadAsset(AssetReferences.stellarGlassRamp).WaitForCompletion());
            glassVFXMat.SetInt("_Cull", 0);
            glassVFXMat.EnableKeyword("USE_CLOUDS");
            glassVFXMat.SetColor(tintColorKey, Color.white);
            glassVFXMat.SetFloat(alphaBoostKey, 1f);
            glassVFXMat.SetFloat(alphaBiasKey, 0f);
            glassVFXMat.SetTexture(cloud1TexKey, AssetAsyncReferenceManager<Texture>.LoadAsset(new AssetReferenceT<Texture>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Common_TiledTextures.texCloudCrackedIceInverted_png)).WaitForCompletion());
            glassVFXMat.SetTexture(cloud2TexKey, AssetAsyncReferenceManager<Texture>.LoadAsset(new AssetReferenceT<Texture>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Common_TiledTextures.texCloudDifferenceBW2_png)).WaitForCompletion());
            #region Delusion
            AssetAsyncReferenceManager<GameObject>.LoadAsset(AssetReferences.delusionHitEffect).Completed += x =>
            {
                EffectComponent effect = x.Result.AddComponent<EffectComponent>();
                effect.positionAtReferencedTransform = true;
                effect.parentToReferencedTransform = false;
                VFXAttributes vfx = x.Result.AddComponent<VFXAttributes>();
                vfx.vfxPriority = VFXAttributes.VFXPriority.Always;
                vfx.vfxIntensity = VFXAttributes.VFXIntensity.Medium;
                vfx.DoNotPool = false;
                ShakeEmitter shakeEmitter = x.Result.AddComponent<ShakeEmitter>();
                shakeEmitter.amplitudeTimeDecay = true;
                shakeEmitter.duration = 0.25f;
                shakeEmitter.radius = 75f;
                shakeEmitter.scaleShakeRadiusWithLocalScale = false;

                shakeEmitter.wave = new Wave
                {
                    amplitude = 0.2f,
                    frequency = 10f,
                    cycleOffset = 0f
                };
                x.Result.AddComponent<NetworkIdentity>();
                Texture delusionRamp = AssetAsyncReferenceManager<Texture>.LoadAsset(AssetReferences.delusionRamp).WaitForCompletion();
                Material delusionHitspark = new Material(AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Common_VFX.matOmniHitspark3Generic_mat)).WaitForCompletion());
                delusionHitspark.SetTexture(remapTexKey, delusionRamp);
                delusionHitspark.SetFloat(alphaBoostKey, 1.2f);
                x.Result.transform.GetChild(2).GetComponent<ParticleSystemRenderer>().sharedMaterial = AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Common_VFX.matTracerBrightTransparent_mat)).WaitForCompletion();
                x.Result.transform.GetChild(3).GetComponent<ParticleSystemRenderer>().sharedMaterial = delusionHitspark;
                Material delusionOrb = new Material(AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_DLC1_VoidSurvivor.matVoidSurvivorBlasterSphereAreaIndicator_mat)).WaitForCompletion());
                delusionOrb.SetTexture(remapTexKey, AssetAsyncReferenceManager<Texture>.LoadAsset(AssetReferences.delusionOrbRamp).WaitForCompletion());
                delusionOrb.EnableKeyword("VERTEXCOLOR");
                x.Result.transform.GetChild(4).GetComponent<ParticleSystemRenderer>().sharedMaterial = delusionOrb;
                x.Result.transform.GetChild(5).GetComponent<ParticleSystemRenderer>().sharedMaterial = AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Common_VFX.matOmniHitspark2Generic_mat)).WaitForCompletion();
                x.Result.transform.GetChild(6).GetComponent<ParticleSystemRenderer>().sharedMaterial = AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Common_VFX.matInverseDistortion_mat)).WaitForCompletion();
                Material delusionSparkle = new Material(AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Common_VFX.matWideGlow_mat)).WaitForCompletion());
                delusionSparkle.SetTexture(remapTexKey, delusionRamp);
                delusionSparkle.SetFloat(invFadeKey, 0.25f);
                delusionSparkle.SetFloat(boostKey, 2f);
                delusionSparkle.SetInt("_ZTest", 8);
                delusionSparkle.SetFloat("_DepthOffset", -3f);
                x.Result.transform.GetChild(7).GetComponent<ParticleSystemRenderer>().sharedMaterial = delusionSparkle;
                x.Result.transform.GetChild(8).GetComponent<ParticleSystemRenderer>().sharedMaterial = delusionSparkle;
                var light = x.Result.transform.Find("DelusionHitLight").GetComponent<Light>();
                vfx.optionalLights = [light];
                var lightCurve = light.gameObject.AddComponent<LightIntensityCurve>();
                lightCurve.timeMax = 0.35f;
                lightCurve.curve = AnimationCurve.EaseInOut(0, 1, 1, 0);
                GenericElementEffectComponent component = x.Result.AddComponent<GenericElementEffectComponent>();
                ParticleSystemRenderer delusionRingParticleRenderer = x.Result.transform.GetChild(0).GetComponent<ParticleSystemRenderer>();
                delusionRingParticleRenderer.mesh = ringMesh;
                delusionRingParticleRenderer.sharedMaterial = genericRingMat;
                component.icon = x.Result.transform.GetChild(9).GetComponent<ParticleSystemRenderer>();
                component.particlesToRecolor = [
                    delusionRingParticleRenderer.GetComponent<ParticleSystem>(),
                    x.Result.transform.GetChild(1).GetComponent<ParticleSystem>(),
                    x.Result.transform.GetChild(2).GetComponent<ParticleSystem>(),
                    x.Result.transform.GetChild(3).GetComponent<ParticleSystem>(),
                    x.Result.transform.GetChild(4).GetComponent<ParticleSystem>(),
                    x.Result.transform.GetChild(7).GetComponent<ParticleSystem>(),
                    x.Result.transform.GetChild(8).GetComponent<ParticleSystem>(),
                    x.Result.transform.GetChild(9).GetComponent<ParticleSystem>()];
                component.lightToRecolor = light;
                x.Result.AddComponent<DestroyOnTimer>().duration = 0.6f;

                AddNewEffectDef(x.Result, "Play_item_lunar_secondaryReplace_explode");
            };

            AssetAsyncReferenceManager<GameObject>.LoadAsset(new AssetReferenceT<GameObject>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Tonic.TonicBuffEffect_prefab)).Completed += x =>
            {
                GameObject delusionActiveEffect = PrefabAPI.InstantiateClone(x.Result, "DelusionActiveEffect", false);
                VFXAttributes vfx = delusionActiveEffect.AddComponent<VFXAttributes>();
                vfx.vfxPriority = VFXAttributes.VFXPriority.Always;
                vfx.vfxIntensity = VFXAttributes.VFXIntensity.Low;
                vfx.DoNotPool = false;
                var particle = delusionActiveEffect.transform.GetChild(0).GetChild(0).GetComponent<ParticleSystem>();
                ParticleSystem.MainModule main = particle.main;
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.3f, 0.35f, 0.4f));
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;

                var temp = delusionActiveEffect.GetComponent<TemporaryVisualEffect>();
                var delusion = delusionActiveEffect.AddComponent<DelusionTemporaryVisualEffect>();

                temp.enterComponents = temp.enterComponents.Append(delusion).ToArray();
                delusion.enabled = false;

                AssetAsyncReferenceManager<PostProcessProfile>.LoadAsset(new AssetReferenceT<PostProcessProfile>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_title_PostProcessing.ppLocalDoppelganger_asset)).Completed += y =>
                {
                    PostProcessProfile ppProfile = ScriptableObject.Instantiate(y.Result);
                    ppProfile.RemoveSettings<ColorGrading>();

                    var pp = delusionActiveEffect.transform.GetChild(1).GetChild(0).GetComponent<PostProcessVolume>();
                    RuntimeUtilities.DestroyProfile(pp.profile, true);
                    pp.sharedProfile = ppProfile;
                    pp.GetComponent<PostProcessDuration>().ppWeightCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 0.5f);
                    delusionActiveEffect.GetComponent<PostProcessDuration>().ppWeightCurve = AnimationCurve.EaseInOut(0f, 0.5f, 1f, 0f);
                };

                TempVisualEffectAPI.AddTemporaryVisualEffect(delusionActiveEffect, (body) => { return body.HasBuff(Buffs.delusionActiveBuff); });
            };
            #endregion

            #region Lunar Reactions
            Material lunarVFXSymbol = new Material(AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Common_VFX.matOmniRing1Generic_mat)).WaitForCompletion());
            lunarVFXSymbol.SetTexture(mainTexKey, AssetAsyncReferenceManager<Texture>.LoadAsset(AssetReferences.lunarVFXSymbol).WaitForCompletion());
            lunarVFXSymbol.SetTexture(remapTexKey, AssetAsyncReferenceManager<Texture>.LoadAsset(new AssetReferenceT<Texture>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Common_ColorRamps.texRampTritoneSmoothed_png)).WaitForCompletion());
            lunarVFXSymbol.SetFloat(alphaBoostKey, 4.5f);
            lunarVFXSymbol.SetFloat("_DepthOffset", -3f);
            lunarVFXSymbol.SetFloat(invFadeKey, 0.35f);
            lunarVFXSymbol.SetFloat("_ZTest", 8f);
            Material kuuvahkiTrail = AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_DLC2_Seeker.matSpiritPunchSoftRay_mat)).WaitForCompletion();
            Material lunarLineMaterial = new Material(AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_DLC2_Elites_EliteBead.matEliteBeadSpikeGrowthRing_mat)).WaitForCompletion());
            lunarLineMaterial.SetTexture(remapTexKey, lunarVFXSymbol.GetTexture(remapTexKey));
            lunarLineMaterial.SetTextureScale(mainTexKey, new Vector2(10f, -0.1f));
            lunarLineMaterial.EnableKeyword("VERTEXCOLOR");
            Mesh lunarLineMesh = AssetAsyncReferenceManager<Mesh>.LoadAsset(new AssetReferenceT<Mesh>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Common_VFX.mdlVFXDonut1_fbx_donut1Mesh_)).WaitForCompletion();

            Material lunarDecal = new Material(AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_LunarExploder.matLunarExploderDeathDecal_mat)).WaitForCompletion());
            lunarDecal.name = "matLunarDecal";
            lunarDecal.SetColor("_Color", new Color(8f, 8f, 8f));
            lunarDecal.SetTexture("_MaskTex", AssetAsyncReferenceManager<Texture>.LoadAsset(AssetReferences.lunarDecal).WaitForCompletion());
            lunarDecal.SetTexture(remapTexKey, AssetAsyncReferenceManager<Texture>.LoadAsset(new AssetReferenceT<Texture>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Common_ColorRamps.texRampGalaxy_png)).WaitForCompletion());
            lunarDecal.SetFloat(alphaBoostKey, 0.5f);
            lunarDecal.SetTexture(cloud1TexKey, null);
            lunarDecal.SetTexture(cloud2TexKey, AssetAsyncReferenceManager<Texture>.LoadAsset(new AssetReferenceT<Texture>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Common.texCloudWaterFoam3_tga)).WaitForCompletion());

            AssetAsyncReferenceManager<GameObject>.LoadAsset(AssetReferences.lunarChargedLightningEffect).Completed += x =>
            {
                EffectComponent effect = x.Result.AddComponent<EffectComponent>();
                effect.positionAtReferencedTransform = true;
                effect.parentToReferencedTransform = false;
                VFXAttributes vfx = x.Result.AddComponent<VFXAttributes>();
                vfx.vfxPriority = VFXAttributes.VFXPriority.Always;
                vfx.vfxIntensity = VFXAttributes.VFXIntensity.Medium;
                vfx.DoNotPool = false;
                ShakeEmitter shakeEmitter = x.Result.AddComponent<ShakeEmitter>();
                shakeEmitter.amplitudeTimeDecay = true;
                shakeEmitter.duration = 0.25f;
                shakeEmitter.radius = 80f;
                shakeEmitter.scaleShakeRadiusWithLocalScale = false;

                shakeEmitter.wave = new Wave
                {
                    amplitude = 0.6f,
                    frequency = 40f,
                    cycleOffset = 0f
                };
                x.Result.AddComponent<NetworkIdentity>();
                AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_DLC2_FalseSonBoss.matPrimeDevastatorChargeVFX1_mat)).Completed += y =>
                {
                    Material lightningMat = new Material(y.Result);
                    lightningMat.SetTexture(remapTexKey, electroRamp);
                    lightningMat.SetColor(tintColorKey, Color.white);
                    lightningMat.SetInt("_DstBlend", 10);
                    x.Result.transform.Find("LunarChargedLightning").GetComponent<ParticleSystemRenderer>().trailMaterial = lightningMat;
                };
                ParticleSystemRenderer donutParticleRenderer = x.Result.transform.Find("LunarChargedDonut5").GetComponent<ParticleSystemRenderer>();
                donutParticleRenderer.mesh = AssetAsyncReferenceManager<Mesh>.LoadAsset(new AssetReferenceT<Mesh>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Common_VFX.mdlVFXDonut5_fbx_donut5Mesh_)).WaitForCompletion();
                AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_DLC3_MealPrep.matMealPrepUIFlames2_mat)).Completed += y =>
                {
                    Material donutMat = new Material(y.Result);
                    AssetAsyncReferenceManager<Texture>.LoadAsset(new AssetReferenceT<Texture>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_DLC2.texRampTritoneHShrine_png)).Completed += z =>
                    {
                        donutMat.SetTexture(remapTexKey, z.Result);
                    };
                    donutParticleRenderer.sharedMaterial = donutMat;
                };
                var flash = AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Common_VFX.matTracerBright_mat)).WaitForCompletion();
                x.Result.transform.Find("LunarChargedFlash").GetComponent<ParticleSystemRenderer>().sharedMaterial = flash;
                x.Result.transform.Find("LunarChargedSparks").GetComponent<ParticleSystemRenderer>().sharedMaterial = flash;
                x.Result.transform.Find("LunarChargedDistortion").GetComponent<ParticleSystemRenderer>().sharedMaterial = AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Common_VFX.matInverseDistortion_mat)).WaitForCompletion();
                x.Result.transform.Find("LunarChargedElectricity").GetComponent<ParticleSystemRenderer>().trailMaterial = electroTrailMaterial;
                x.Result.transform.Find("LunarChargedElectricityDark").GetComponent<ParticleSystemRenderer>().trailMaterial = darkElectricTrailMaterial;
                x.Result.transform.Find("LunarChargedLunarSymbol").GetComponent<ParticleSystemRenderer>().sharedMaterial = lunarVFXSymbol;
                var lunarLines = x.Result.transform.Find("LunarChargedLunarLines").GetComponent<ParticleSystemRenderer>();
                lunarLines.sharedMaterial = lunarLineMaterial;
                lunarLines.mesh = lunarLineMesh;
                var kuuvahkiRise = x.Result.transform.Find("LunarChargedKuuvahkiRise");
                kuuvahkiRise.GetComponent<ParticleSystemRenderer>().trailMaterial = kuuvahkiTrail;
                var kuuvahkiRiseRotate = kuuvahkiRise.gameObject.AddComponent<RotateObject>();
                kuuvahkiRiseRotate.rotationSpeed = new Vector3(0, 40, 0);
                var kuuvahkiRing = x.Result.transform.Find("LunarChargedKuuvahkiRing");
                kuuvahkiRing.GetComponent<ParticleSystemRenderer>().trailMaterial = kuuvahkiTrail;
                var kuuvahkiRingRotate = kuuvahkiRing.gameObject.AddComponent<RotateObject>();
                kuuvahkiRingRotate.rotationSpeed = new Vector3(0, 100, 0);
                var light = x.Result.transform.Find("LunarChargedLight");
                vfx.optionalLights = [light.GetComponent<Light>()];
                var lightCurve = light.gameObject.AddComponent<LightIntensityCurve>();
                lightCurve.timeMax = 0.4f;
                lightCurve.curve = AnimationCurve.EaseInOut(0, 1, 1, 0);
                x.Result.AddComponent<DestroyOnTimer>().duration = 0.75f;

                AddNewEffectDef(x.Result, "Play_item_use_lighningArm");
            };
            ElementalReactionManager.lunarChargeEnemyStrikePrefab = PrefabAPI.CreateEmptyPrefab("LunarChargeEnemyInstance");
            ElementalReactionManager.lunarChargeEnemyStrikePrefab.AddComponent<EnemyLunarChargeInstance>();

            EnemyLunarChargeInstance.warningPrefab = PrefabAPI.InstantiateClone(AssetAsyncReferenceManager<GameObject>.LoadAsset(new AssetReferenceT<GameObject>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_DLC2_meridian_DisableSkillsLightning.LightningStrikePredictionEffect_prefab)).WaitForCompletion(), "LunarChargeWarningEffect");
            EnemyLunarChargeInstance.warningPrefab.AddComponent<NetworkIdentity>();
            var enemyLunarChargeWarningRetimer = EnemyLunarChargeInstance.warningPrefab.GetComponent<EffectRetimer>();
            enemyLunarChargeWarningRetimer.objectScaleCurves = null;
            var enemyLunarChargeWarningLight = EnemyLunarChargeInstance.warningPrefab.transform.GetChild(0).GetComponent<Light>();
            enemyLunarChargeWarningLight.color = new Color(0.6f, 0.3f, 1f);
            enemyLunarChargeWarningLight.intensity = 10f;

            var enemyLunarChargeWarningWall = EnemyLunarChargeInstance.warningPrefab.transform.GetChild(1);
            GameObject.Destroy(enemyLunarChargeWarningWall.GetComponent<ObjectScaleCurve>());
            var enemyLunarChargeWarningWallRenderer = enemyLunarChargeWarningWall.GetComponent<MeshRenderer>();
            Material enemyLunarChargeWarningWallMat = new Material(enemyLunarChargeWarningWall.GetComponent<MeshRenderer>().sharedMaterial);
            enemyLunarChargeWarningWallMat.SetTexture(remapTexKey, electroRamp);
            enemyLunarChargeWarningWallRenderer.sharedMaterial = enemyLunarChargeWarningWallMat;
            var enemyLunarChargeWarningWallGlowRenderer = enemyLunarChargeWarningWall.transform.GetChild(0).GetComponent<ParticleSystemRenderer>();
            Material enemyLunarChargeWarningWallGlowMat = new Material(enemyLunarChargeWarningWallGlowRenderer.sharedMaterial);
            enemyLunarChargeWarningWallGlowMat.SetColor(tintColorKey, new Color(1f, 0.5f, 2f));
            enemyLunarChargeWarningWallGlowRenderer.sharedMaterial = enemyLunarChargeWarningWallGlowMat;
            GameObject.Destroy(enemyLunarChargeWarningWall.transform.Find("Cube").gameObject); // getting rid of the super tall cylinder part

            // don't get the decal from team indicator, there is no team
            var enemyLunarChargeWarningDecalObject = new GameObject("LunarChargeWarningDecal", typeof(MeshFilter), typeof(Decal), typeof(AnimateShaderAlpha), typeof(MeshRenderer));
            enemyLunarChargeWarningDecalObject.transform.SetParent(EnemyLunarChargeInstance.warningPrefab.transform);
            enemyLunarChargeWarningDecalObject.transform.localPosition = Vector3.zero;
            enemyLunarChargeWarningDecalObject.transform.localScale = new Vector3(1.6f, 1.6f, 1.6f);
            enemyLunarChargeWarningDecalObject.GetComponent<MeshFilter>().sharedMesh = AssetAsyncReferenceManager<Mesh>.LoadAsset(new AssetReferenceT<Mesh>(RoR2BepInExPack.GameAssetPathsBetter.Decalicious.DecalCube_asset)).WaitForCompletion();

            var enemyLunarChargeWarningDecal = enemyLunarChargeWarningDecalObject.GetComponent<Decal>();
            enemyLunarChargeWarningDecal.RenderMode = Decal.DecalRenderMode.Deferred;
            enemyLunarChargeWarningDecal.DrawAlbedo = true;
            enemyLunarChargeWarningDecal.DrawNormalAndGloss = false;
            enemyLunarChargeWarningDecal.Material = lunarDecal;
            enemyLunarChargeWarningDecal.Fade = 1f;
            var enemyLunarChargeWarningDecalAlpha = enemyLunarChargeWarningDecal.gameObject.GetComponent<AnimateShaderAlpha>();
            enemyLunarChargeWarningDecalAlpha.decal = enemyLunarChargeWarningDecal;
            enemyLunarChargeWarningDecalAlpha.alphaCurve = AnimationCurve.Linear(0, 0, 1f, 1f);
            enemyLunarChargeWarningDecalAlpha.timeMax = 0.75f;
            enemyLunarChargeWarningRetimer.animateShaderAlphas.Add(enemyLunarChargeWarningDecalAlpha);
            enemyLunarChargeWarningDecal.GetComponent<MeshRenderer>().sharedMaterial = lunarDecal;

            EnemyLunarChargeInstance.warningPrefab.transform.GetChild(2).GetComponent<ParticleSystemRenderer>().trailMaterial = electroTrailMaterial;

            AddNewEffectDef(EnemyLunarChargeInstance.warningPrefab);

            AssetAsyncReferenceManager<GameObject>.LoadAsset(AssetReferences.lunarBloomEffect).Completed += x =>
            {
                EffectComponent effect = x.Result.AddComponent<EffectComponent>();
                effect.positionAtReferencedTransform = true;
                effect.parentToReferencedTransform = false;
                VFXAttributes vfx = x.Result.AddComponent<VFXAttributes>();
                vfx.vfxPriority = VFXAttributes.VFXPriority.Always;
                vfx.vfxIntensity = VFXAttributes.VFXIntensity.Medium;
                vfx.DoNotPool = false;
                ShakeEmitter shakeEmitter = x.Result.AddComponent<ShakeEmitter>();
                shakeEmitter.amplitudeTimeDecay = true;
                shakeEmitter.duration = 1f;
                shakeEmitter.radius = 125f;
                shakeEmitter.scaleShakeRadiusWithLocalScale = false;

                shakeEmitter.wave = new Wave
                {
                    amplitude = 0.35f,
                    frequency = 2.5f,
                    cycleOffset = 0f
                };
                x.Result.AddComponent<NetworkIdentity>();
                var flash = AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Common_VFX.matTracerBright_mat)).WaitForCompletion();
                x.Result.transform.Find("LunarBloomFlash").GetComponent<ParticleSystemRenderer>().sharedMaterial = flash;
                x.Result.transform.Find("LunarBloomSparks").GetComponent<ParticleSystemRenderer>().sharedMaterial = flash;
                x.Result.transform.Find("LunarBloomDistortion").GetComponent<ParticleSystemRenderer>().sharedMaterial = AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_TeamWarCry.matTeamWarCryDistortion_mat)).WaitForCompletion();
                x.Result.transform.Find("LunarBloomLunarSymbol").GetComponent<ParticleSystemRenderer>().sharedMaterial = lunarVFXSymbol;
                x.Result.transform.Find("LunarBloomSplash").GetComponent<ParticleSystemRenderer>().sharedMaterial = AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_DLC2_Seeker.matSpiritPunchSplashOpaque_mat)).WaitForCompletion();
                var ripple = x.Result.transform.Find("LunarBloomRipple").GetComponent<ParticleSystemRenderer>();
                ripple.gameObject.AddComponent<Billboard>();
                ripple.trailMaterial = AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_DLC1_AcidLarva.matAcidLarvaTrail_mat)).WaitForCompletion();
                x.Result.transform.Find("LunarBloomOrbitTrails").GetComponent<ParticleSystemRenderer>().trailMaterial = ripple.trailMaterial;
                x.Result.transform.Find("LunarBloomSplash").GetComponent<ParticleSystemRenderer>().sharedMaterial = AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_DLC1_AcidLarva.matAcidLarvaBlood_mat)).WaitForCompletion();
                var lunarLines = x.Result.transform.Find("LunarBloomLunarLines").GetComponent<ParticleSystemRenderer>();
                lunarLines.sharedMaterial = lunarLineMaterial;
                lunarLines.mesh = lunarLineMesh;
                var lunarLines2 = x.Result.transform.Find("LunarBloomLunarLines2").GetComponent<ParticleSystemRenderer>();
                lunarLines2.sharedMaterial = lunarLineMaterial;
                lunarLines2.mesh = lunarLineMesh;
                var kuuvahkiRing = x.Result.transform.Find("LunarBloomKuuvahkiRing");
                kuuvahkiRing.GetComponent<ParticleSystemRenderer>().trailMaterial = kuuvahkiTrail;
                var kuuvahkiRingRotate = kuuvahkiRing.gameObject.AddComponent<RotateObject>();
                kuuvahkiRingRotate.rotationSpeed = new Vector3(0, 100, 0);
                var light = x.Result.transform.Find("LunarBloomLight");
                vfx.optionalLights = [light.GetComponent<Light>()];
                var lightCurve = light.gameObject.AddComponent<LightIntensityCurve>();
                lightCurve.timeMax = 0.8f;
                lightCurve.curve = AnimationCurve.EaseInOut(0, 1, 1, 0);
                x.Result.AddComponent<DestroyOnTimer>().duration = 1.5f;

                AddNewEffectDef(x.Result, "Play_seeker_skill4_win");
            };

            GameObject lunarCrystallizeController = AssetAsyncReferenceManager<GameObject>.LoadAsset(AssetReferences.lunarCrystallizeController).WaitForCompletion();
            Material lunarCrystallizeControllerMoondrift = new Material(AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Grandparent.matGrandParentSunCore_mat)).WaitForCompletion());
            lunarCrystallizeControllerMoondrift.SetTexture(remapTexKey, AssetAsyncReferenceManager<Texture>.LoadAsset(new AssetReferenceT<Texture>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_DLC1_Common_ColorRamps.texRampConstructLaserTypeB_png)).WaitForCompletion());
            lunarCrystallizeControllerMoondrift.SetFloat(boostKey, 1.5f);
            lunarCrystallizeControllerMoondrift.SetFloat(alphaBoostKey, 7f);
            lunarCrystallizeControllerMoondrift.SetFloat(alphaBiasKey, 0.5f);
            lunarCrystallizeControllerMoondrift.SetFloat("_FresnelPower", -1f);

            Material lunarCrystallizeControllerGlow = new Material(AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_DLC2_Items_ExtraStatsOnLevelUp.matBeadsEnlightenGlow_mat)).WaitForCompletion());
            lunarCrystallizeControllerGlow.SetColor(tintColorKey, new Color(1f, 0.5f, 0.3f));
            lunarCrystallizeControllerGlow.SetTextureScale(mainTexKey, new Vector2(1, 0.5f));
            lunarCrystallizeControllerGlow.SetTextureOffset(mainTexKey, new Vector2(0, 0.5f));
            lunarCrystallizeControllerGlow.SetTextureScale(cloud2TexKey, new Vector2(5, -0.6f));
            lunarCrystallizeControllerGlow.SetTextureOffset(cloud2TexKey, new Vector2(0, 0.6f));
            lunarCrystallizeControllerGlow.SetFloat(boostKey, 1f);
            lunarCrystallizeControllerGlow.SetFloat(alphaBoostKey, 0.5f);
            lunarCrystallizeControllerGlow.SetFloat("_FresnelPower", 0f);

            var lunarCrystallizeControllerController = lunarCrystallizeController.AddComponent<LunarCrystallizeController>();
            lunarCrystallizeControllerController.moondrift1 = lunarCrystallizeController.transform.GetChild(0).GetChild(0).gameObject;
            CreateMoondrift(lunarCrystallizeControllerController.moondrift1, lunarCrystallizeControllerMoondrift, lunarCrystallizeControllerGlow);
            lunarCrystallizeControllerController.moondrift2 = lunarCrystallizeController.transform.GetChild(1).GetChild(0).gameObject;
            CreateMoondrift(lunarCrystallizeControllerController.moondrift2, lunarCrystallizeControllerMoondrift, lunarCrystallizeControllerGlow);
            lunarCrystallizeControllerController.moondrift3 = lunarCrystallizeController.transform.GetChild(2).GetChild(0).gameObject;
            CreateMoondrift(lunarCrystallizeControllerController.moondrift3, lunarCrystallizeControllerMoondrift, lunarCrystallizeControllerGlow);

            AssetAsyncReferenceManager<GameObject>.LoadAsset(AssetReferences.lunarCrystallizeActivatedEffect).Completed += x =>
            {
                EffectComponent effect = x.Result.AddComponent<EffectComponent>();
                effect.positionAtReferencedTransform = true;
                effect.parentToReferencedTransform = true;
                VFXAttributes vfx = x.Result.AddComponent<VFXAttributes>();
                vfx.vfxPriority = VFXAttributes.VFXPriority.Always;
                vfx.vfxIntensity = VFXAttributes.VFXIntensity.Medium;
                vfx.DoNotPool = false;
                ShakeEmitter shakeEmitter = x.Result.AddComponent<ShakeEmitter>();
                shakeEmitter.amplitudeTimeDecay = true;
                shakeEmitter.duration = 0.5f;
                shakeEmitter.radius = 75f;
                shakeEmitter.scaleShakeRadiusWithLocalScale = false;

                shakeEmitter.wave = new Wave
                {
                    amplitude = 0.2f,
                    frequency = 10f,
                    cycleOffset = 0f
                };
                x.Result.AddComponent<NetworkIdentity>();
                var distortion = x.Result.transform.Find("LunarCrystallizeSpinDistortion").GetComponent<ParticleSystemRenderer>();
                distortion.mesh = ringMesh;
                distortion.sharedMaterial = AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_DLC1_ancientloft.matAncientLoft_WaterfallDistortion_mat)).WaitForCompletion();
                var spin = x.Result.transform.Find("LunarCrystallizeSpin").GetComponent<ParticleSystemRenderer>();
                spin.mesh = ringMesh;
                spin.sharedMaterial = AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_DLC2.matGeodeCleanseVFX1_mat)).WaitForCompletion();
                x.Result.transform.Find("LunarCrystallizeLunarSymbol").GetComponent<ParticleSystemRenderer>().sharedMaterial = lunarVFXSymbol;
                var lunarLines = x.Result.transform.Find("LunarCrystallizeLunarLines").GetComponent<ParticleSystemRenderer>();
                lunarLines.sharedMaterial = lunarLineMaterial;
                lunarLines.mesh = lunarLineMesh;
                var kuuvahkiRing = x.Result.transform.Find("LunarCrystallizeKuuvahkiRing");
                kuuvahkiRing.GetComponent<ParticleSystemRenderer>().trailMaterial = kuuvahkiTrail;
                var kuuvahkiRingRotate = kuuvahkiRing.gameObject.AddComponent<RotateObject>();
                kuuvahkiRingRotate.rotationSpeed = new Vector3(0, 100, 0);
                var light = x.Result.transform.Find("LunarCrystallizeLight");
                vfx.optionalLights = [light.GetComponent<Light>()];
                var lightCurve = light.gameObject.AddComponent<LightIntensityCurve>();
                lightCurve.timeMax = 0.55f;
                lightCurve.curve = AnimationCurve.EaseInOut(0, 1, 1, 0);
                x.Result.AddComponent<DestroyOnTimer>().duration = 0.7f;

                AddNewEffectDef(x.Result, "Play_Seeker_PalmBlast_HealImpact");
            };
            #endregion
            #region Stellar Reactions
            // Use Frost Relic zone as reference for Stellar Conduct
            Material stellarStarInteriorMat = AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_ElementalRings.matIceRingGemstone_mat)).WaitForCompletion();
            Material stellarStarExteriorMat = new Material(AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_DLC2_Child.matChildStarCore_mat)).WaitForCompletion());
            stellarStarExteriorMat.SetColor(tintColorKey, new Color(0.4f, 0.9f, 0.9f));
            stellarStarExteriorMat.SetTexture(remapTexKey, AssetAsyncReferenceManager<Texture>.LoadAsset(new AssetReferenceT<Texture>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_DLC2_Items_TeleportOnLowHealth.texRampUnstableTransmitter_png)).WaitForCompletion());
            stellarStarExteriorMat.SetFloat(boostKey, 1f);
            stellarStarExteriorMat.DisableKeyword("FRESNEL");
            stellarStarExteriorMat.SetFloat(alphaBoostKey, 0.3f);
            stellarStarExteriorMat.SetFloat(alphaBiasKey, 0.6f);
            Material stellarSparkle = new Material(AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_DLC2_FalseSonBoss.matLunarGazeFireLaser1_mat)).WaitForCompletion());
            stellarSparkle.SetColor(tintColorKey, new Color(0.45f, 0.5f, 1f));
            Material stellarSparkleDark = new Material(AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_DLC2_FalseSonBoss.matLunarGazeFireLaser1_mat)).WaitForCompletion());
            stellarSparkleDark.SetTexture(remapTexKey, AssetAsyncReferenceManager<Texture>.LoadAsset(AssetReferences.delusionRamp).WaitForCompletion());
            stellarSparkleDark.SetColor(tintColorKey, new Color(0.45f, 0.5f, 1f));
            stellarSparkleDark.SetFloat(alphaBoostKey, 1.3f);
            stellarSparkleDark.DisableKeyword("DISABLEREMAP");
            Material stellarWind = new Material(genericRingMat);
            stellarWind.SetColor(tintColorKey, new Color(0.03f, 0.03f, 0.1f));

            AssetAsyncReferenceManager<GameObject>.LoadAsset(AssetReferences.stellarConductFieldEffect).Completed += x =>
            {
                EffectComponent effect = x.Result.AddComponent<EffectComponent>();
                effect.positionAtReferencedTransform = true;
                effect.parentToReferencedTransform = false;
                VFXAttributes vfx = x.Result.AddComponent<VFXAttributes>();
                vfx.vfxPriority = VFXAttributes.VFXPriority.Always;
                vfx.vfxIntensity = VFXAttributes.VFXIntensity.Medium;
                vfx.DoNotCullPool = true;
                vfx.DoNotPool = false;

                var stellarConductController = x.Result.AddComponent<StellarConduct>();

                stellarConductController.starTransform = x.Result.transform.GetChild(0);
                stellarConductController.starTransform.GetComponent<MeshRenderer>().sharedMaterials = [stellarStarInteriorMat, stellarStarExteriorMat];
                var stellarConductLight = stellarConductController.starTransform.GetChild(1).gameObject.AddComponent<LightIntensityCurve>();
                stellarConductLight.timeMax = 1f;
                stellarConductLight.curve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
                stellarConductController.radiusTransform = x.Result.transform.GetChild(1);
                Material radiusAurora = new Material(AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_DLC3_ironalluvium2.matIA2Aurora_mat)).WaitForCompletion());
                radiusAurora.SetTexture(mainTexKey, AssetAsyncReferenceManager<Texture>.LoadAsset(new AssetReferenceT<Texture>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Common_VFX_ParticleMasks.texAlphaGradient2Mask_png)).WaitForCompletion());
                radiusAurora.SetTextureScale(mainTexKey, new Vector2(1f, 2f));
                radiusAurora.SetTextureOffset(mainTexKey, new Vector2(0f, 0.5f));
                radiusAurora.SetTextureScale(cloud2TexKey, new Vector2(2f, -1f));
                radiusAurora.SetTextureOffset(cloud2TexKey, new Vector2(0f, 0.2f));
                radiusAurora.SetFloat(boostKey, 1f);
                radiusAurora.SetColor(tintColorKey, new Color(0.17f, 0.24f, 1f));
                radiusAurora.EnableKeyword("FRESNEL");
                radiusAurora.SetFloat("_FresnelPower", 0.3f);
                stellarConductController.radiusTransform.GetComponent<MeshRenderer>().sharedMaterials = [AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_BurnNearby.matHelfireRangeIndicator_mat)).WaitForCompletion(), radiusAurora];
                stellarConductController.starTransform.GetChild(2).GetComponent<ParticleSystemRenderer>().sharedMaterial = AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Golem.matShockwave1_mat)).WaitForCompletion();
                stellarConductController.radiusTransform.GetChild(0).GetComponent<ParticleSystemRenderer>().sharedMaterial = AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Common_VFX.matTracerBrightTransparent_mat)).WaitForCompletion();

                stellarConductController.releaseParticle = x.Result.transform.GetChild(2).GetComponent<ParticleSystem>();
                stellarConductController.releaseParticle.GetComponent<ParticleSystemRenderer>().sharedMaterial = AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_DLC2_FalseSonBoss.matLunarGazeFireLaser3_mat)).WaitForCompletion();
                var releaseRing = stellarConductController.releaseParticle.transform.GetChild(0).GetComponent<ParticleSystemRenderer>();
                releaseRing.mesh = ringMesh;
                releaseRing.sharedMaterial = stellarWind;
                stellarConductController.releaseParticle.transform.GetChild(1).GetComponent<ParticleSystemRenderer>().sharedMaterial = stellarSparkle;
            };

            AssetAsyncReferenceManager<GameObject>.LoadAsset(AssetReferences.stellarConductDespawnEffect).Completed += x =>
            {
                EffectComponent effect = x.Result.AddComponent<EffectComponent>();
                effect.positionAtReferencedTransform = true;
                effect.parentToReferencedTransform = false;
                VFXAttributes vfx = x.Result.AddComponent<VFXAttributes>();
                vfx.vfxPriority = VFXAttributes.VFXPriority.Medium;
                vfx.vfxIntensity = VFXAttributes.VFXIntensity.Low;
                vfx.DoNotPool = false;

                x.Result.transform.GetChild(0).GetComponent<ParticleSystemRenderer>().sharedMaterial = glassVFXMat;
                x.Result.transform.GetChild(1).GetComponent<ParticleSystemRenderer>().sharedMaterial = distortionFaded;
                x.Result.transform.GetChild(2).GetComponent<ParticleSystemRenderer>().sharedMaterial = glassVFXMat;
                x.Result.transform.GetChild(3).GetComponent<ParticleSystemRenderer>().sharedMaterial = stellarSparkle;
                x.Result.AddComponent<DestroyOnTimer>().duration = 1f;

                AddNewEffectDef(x.Result);
            };

            ElementalReactionManager.stellarSwirlProjectilePrefab = PrefabAPI.CreateEmptyPrefab("StellarSwirlProjectile");
            ElementalReactionManager.stellarSwirlProjectilePrefab.AddComponent<StellarSwirlProjectile>();
            var stellarSwirlProjController = ElementalReactionManager.stellarSwirlProjectilePrefab.GetComponent<ProjectileController>();
            stellarSwirlProjController.allowPrediction = false;
            stellarSwirlProjController.ghostPrefabAddress = AssetReferences.stellarSwirlVortex1Effect;
            var stellarSwirlExplosion = ElementalReactionManager.stellarSwirlProjectilePrefab.GetComponent<ProjectileExplosion>();
            stellarSwirlExplosion.blastRadius = StaticValues.stellarSwirlMinRadius;
            stellarSwirlExplosion.blastDamageCoefficient = 1f;
            stellarSwirlExplosion.blastProcCoefficient = 1f;
            stellarSwirlExplosion.falloffModel = BlastAttack.FalloffModel.None;
            stellarSwirlExplosion.bonusBlastForce = Vector3.up * 500f;
            stellarSwirlExplosion.explosionEffect = AssetAsyncReferenceManager<GameObject>.LoadAsset(AssetReferences.stellarSwirlExplosion1).WaitForCompletion();
            stellarSwirlExplosion.preserveExplosionOrientation = true;

            Content.AddProjectilePrefab(ElementalReactionManager.stellarSwirlProjectilePrefab);

            GameObject stellarSwirlVortexEffect = AssetAsyncReferenceManager<GameObject>.LoadAsset(AssetReferences.stellarSwirlVortex1Effect).WaitForCompletion();
            EffectComponent stellarSwirlVortexEffectEff = stellarSwirlVortexEffect.AddComponent<EffectComponent>();
            stellarSwirlVortexEffectEff.positionAtReferencedTransform = true;
            stellarSwirlVortexEffectEff.parentToReferencedTransform = false;
            VFXAttributes stellarSwirlVortexEffectVFX = stellarSwirlVortexEffect.AddComponent<VFXAttributes>();
            stellarSwirlVortexEffectVFX.vfxPriority = VFXAttributes.VFXPriority.Always;
            stellarSwirlVortexEffectVFX.vfxIntensity = VFXAttributes.VFXIntensity.Medium;
            stellarSwirlVortexEffectVFX.DoNotPool = false;
            StellarSwirlProjectileGhost stellarSwirlVortexEffectGhostController = stellarSwirlVortexEffect.AddComponent<StellarSwirlProjectileGhost>();

            stellarSwirlVortexEffect.AddComponent<ProjectileGhostController>();

            var stellarSwirlVortexEffectStar = stellarSwirlVortexEffect.transform.GetChild(0);
            var stellarSwirlVortexEffectOrb = stellarSwirlVortexEffect.transform.GetChild(1);
            stellarSwirlVortexEffectOrb.gameObject.AddComponent<RotateObject>().rotationSpeed = new Vector3(0, 30, 0);
            stellarSwirlVortexEffectStar.GetComponent<MeshRenderer>().sharedMaterials = [stellarStarInteriorMat, stellarStarExteriorMat];
            stellarSwirlVortexEffectGhostController.starScaleCurve = stellarSwirlVortexEffectStar.gameObject.AddComponent<ObjectScaleCurve>();
            stellarSwirlVortexEffectGhostController.starScaleCurve.timeMax = 0.35f;
            stellarSwirlVortexEffectGhostController.starScaleCurve.useOverallCurveOnly = true;
            stellarSwirlVortexEffectGhostController.starScaleCurve.overallCurve = AnimationCurve.EaseInOut(0, 1f, 1f, 1.1f);
            stellarSwirlVortexEffectGhostController.starScaleCurve.enabled = false;
            stellarSwirlVortexEffectGhostController.starScaleCurve.resetOnDisable = true;
            Material stellarSwirlVortexEffectOrbMat = new Material(AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Mage.matMageIce_mat)).WaitForCompletion());
            stellarSwirlVortexEffectOrbMat.SetInt("_Cull", 0);
            StellarSwirlProjectileGhost.upgradedOrbMaterial = new Material(stellarSwirlVortexEffectOrbMat);
            stellarSwirlVortexEffectOrbMat.SetFloat("_FresnelBoost", 2f);
            stellarSwirlVortexEffectOrbMat.SetColor("_Color", new Color(0.68f, 0.72f, 1f)); // for upgraded, don't change tint or fresnel boost
            StellarSwirlProjectileGhost.orbMaterial = stellarSwirlVortexEffectOrbMat;
            stellarSwirlVortexEffectGhostController.orbRenderer = stellarSwirlVortexEffectOrb.GetComponent<MeshRenderer>();
            stellarSwirlVortexEffectGhostController.orbRenderer.sharedMaterial = stellarSwirlVortexEffectOrbMat;
            stellarSwirlVortexEffectGhostController.orbScaleCurve = stellarSwirlVortexEffectOrb.gameObject.AddComponent<ObjectScaleCurve>();
            stellarSwirlVortexEffectGhostController.orbScaleCurve.timeMax = 0.2f;
            stellarSwirlVortexEffectGhostController.orbScaleCurve.useOverallCurveOnly = true;
            stellarSwirlVortexEffectGhostController.orbScaleCurve.overallCurve = AnimationCurve.EaseInOut(0, 1f, 1f, 1.2f);
            stellarSwirlVortexEffectGhostController.orbScaleCurve.enabled = false;
            stellarSwirlVortexEffectGhostController.orbScaleCurve.resetOnDisable = true;
            var stellarSwirlVortexEffectOrbCurve = stellarSwirlVortexEffectOrb.gameObject.AddComponent<ObjectScaleCurve>();
            stellarSwirlVortexEffectOrbCurve.timeMax = 0.3f;
            stellarSwirlVortexEffectOrbCurve.useOverallCurveOnly = true;
            stellarSwirlVortexEffectOrbCurve.overallCurve = AnimationCurve.EaseInOut(0, 0.65f, 1f, 1f);
            stellarSwirlVortexEffect.transform.GetChild(2).GetComponent<ParticleSystemRenderer>().sharedMaterial = glassVFXMat;
            stellarSwirlVortexEffectOrb.GetChild(0).GetComponent<ParticleSystemRenderer>().sharedMaterial = AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Golem.matShockwave1_mat)).WaitForCompletion();
            var stellarSwirlRing = stellarSwirlVortexEffect.transform.GetChild(5).GetComponent<ParticleSystemRenderer>();
            stellarSwirlRing.sharedMaterial = stellarWind;
            stellarSwirlRing.mesh = ringMesh;

            AssetAsyncReferenceManager<GameObject>.LoadAsset(AssetReferences.stellarSwirlSpawnEffect).Completed += x =>
            {
                EffectComponent effect = x.Result.AddComponent<EffectComponent>();
                effect.positionAtReferencedTransform = true;
                effect.parentToReferencedTransform = false;
                VFXAttributes vfx = x.Result.AddComponent<VFXAttributes>();
                vfx.vfxPriority = VFXAttributes.VFXPriority.Always;
                vfx.vfxIntensity = VFXAttributes.VFXIntensity.Low;
                vfx.DoNotPool = false;
                x.Result.AddComponent<DestroyOnTimer>().duration = 0.55f;

                var stellarSwirlExplode1Ring = x.Result.transform.GetChild(0).GetComponent<ParticleSystemRenderer>();
                stellarSwirlExplode1Ring.sharedMaterial = genericRingMat;
                stellarSwirlExplode1Ring.mesh = ringMesh;
                x.Result.transform.GetChild(2).GetComponent<ParticleSystemRenderer>().sharedMaterial = AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_DLC3_Items_ShockDamageAura.matDroneShockDamageGlowBurst_mat)).WaitForCompletion();

                AddNewEffectDef(x.Result);
            };

            EffectComponent effect = stellarSwirlExplosion.explosionEffect.AddComponent<EffectComponent>();
            effect.positionAtReferencedTransform = true;
            effect.parentToReferencedTransform = false;
            VFXAttributes vfx = stellarSwirlExplosion.explosionEffect.AddComponent<VFXAttributes>();
            vfx.vfxPriority = VFXAttributes.VFXPriority.Always;
            vfx.vfxIntensity = VFXAttributes.VFXIntensity.Medium;
            vfx.DoNotPool = false;

            var stellarSwirlExplode1Ring = stellarSwirlExplosion.explosionEffect.transform.GetChild(0).GetComponent<ParticleSystemRenderer>();
            stellarSwirlExplode1Ring.sharedMaterial = stellarWind;
            stellarSwirlExplode1Ring.mesh = ringMesh;
            stellarSwirlExplosion.explosionEffect.transform.GetChild(1).GetComponent<ParticleSystemRenderer>().sharedMaterial = stellarSparkleDark;
            stellarSwirlExplosion.explosionEffect.AddComponent<DestroyOnTimer>().duration = 0.8f;
            var stellarSwirlExplode1RingSmall = stellarSwirlExplosion.explosionEffect.transform.GetChild(3).GetComponent<ParticleSystemRenderer>();
            stellarSwirlExplode1RingSmall.sharedMaterial = stellarWind;
            stellarSwirlExplode1RingSmall.mesh = ringMesh;
            stellarSwirlExplosion.explosionEffect.transform.GetChild(4).GetComponent<ParticleSystemRenderer>().sharedMaterial = glassVFXMat;

            AddNewEffectDef(stellarSwirlExplosion.explosionEffect, "Play_bandit2_shift_exit");

            AssetAsyncReferenceManager<GameObject>.LoadAsset(AssetReferences.stellarSwirlExplosion2).Completed += x =>
            {
                EffectComponent effect = x.Result.AddComponent<EffectComponent>();
                effect.positionAtReferencedTransform = true;
                effect.parentToReferencedTransform = false;
                VFXAttributes vfx = x.Result.AddComponent<VFXAttributes>();
                vfx.vfxPriority = VFXAttributes.VFXPriority.Always;
                vfx.vfxIntensity = VFXAttributes.VFXIntensity.Medium;
                vfx.DoNotPool = false;

                var stellarSwirlExplode1Ring = x.Result.transform.GetChild(0).GetComponent<ParticleSystemRenderer>();
                stellarSwirlExplode1Ring.sharedMaterial = genericRingMat;
                stellarSwirlExplode1Ring.mesh = ringMesh;
                x.Result.transform.GetChild(1).GetComponent<ParticleSystemRenderer>().sharedMaterial = stellarSparkleDark;
                x.Result.AddComponent<DestroyOnTimer>().duration = 0.8f;
                var stellarSwirlExplode1RingSmall = x.Result.transform.GetChild(3).GetComponent<ParticleSystemRenderer>();
                stellarSwirlExplode1RingSmall.sharedMaterial = stellarWind;
                stellarSwirlExplode1RingSmall.mesh = ringMesh;
                x.Result.transform.GetChild(4).GetComponent<ParticleSystemRenderer>().sharedMaterial = glassVFXMat;
                x.Result.transform.GetChild(5).GetComponent<ParticleSystemRenderer>().sharedMaterial = glassVFXMat;

                AddNewEffectDef(x.Result, "Play_bandit2_shift_exit");
            };
            #endregion
            #endregion
        }
        private static void CreateMoondrift(GameObject moondrift, Material material, Material glowMaterial)
        {
            moondrift.transform.GetComponent<MeshRenderer>().sharedMaterial = material;
            moondrift.transform.GetChild(0).GetComponent<MeshRenderer>().sharedMaterial = glowMaterial;
            var mainAlpha = moondrift.AddComponent<AnimateShaderAlpha>();
            mainAlpha.timeMax = 0.2f;
            mainAlpha.alphaCurve = AnimationCurve.EaseInOut(0, 0, 1f, 1f);
            var glowAlpha = moondrift.transform.GetChild(0).gameObject.AddComponent<AnimateShaderAlpha>();
            glowAlpha.timeMax = 0.4f;
            glowAlpha.alphaCurve = AnimationCurve.EaseInOut(0, 0, 1f, 1f);
            moondrift.transform.GetChild(1).GetComponent<ParticleSystemRenderer>().sharedMaterial = AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Common_VFX.matInverseDistortion_mat)).WaitForCompletion();
            moondrift.transform.GetChild(2).GetComponent<ParticleSystemRenderer>().sharedMaterial = AssetAsyncReferenceManager<Material>.LoadAsset(new AssetReferenceT<Material>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_DLC2_Child.matChildStarGlow_mat)).WaitForCompletion();
        }

        public static Material CreateVisionMaterial(AssetReferenceT<Texture> icon, AssetReferenceT<Texture> remapTex, float alphaBoost = 1f, bool smoothShading = true)
        {
            Material vision = new Material(Addressables.LoadAssetAsync<Shader>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Shaders.HGOpaqueCloudRemap_shader).WaitForCompletion());
            vision.name = "matElementalReactionsVision";
            vision.EnableKeyword("EMISSIONFROMALBEDO");
            vision.EnableKeyword("DITHER");
            vision.EnableKeyword("USE_CLOUDS");
            vision.EnableKeyword("USE_UV1");
            vision.EnableKeyword("_EMISSION");

            vision.SetTexture(mainTexKey, AssetAsyncReferenceManager<Texture>.LoadAsset(icon).WaitForCompletion());

            vision.SetTexture(cloud1TexKey, AssetAsyncReferenceManager<Texture>.LoadAsset(new AssetReferenceT<Texture>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_DLC2_Chef.texChefOilDecalMask_png)).WaitForCompletion());
            vision.SetTextureScale(cloud1TexKey, new Vector2(1, 0.3f));

            vision.SetTexture(cloud2TexKey, AssetAsyncReferenceManager<Texture>.LoadAsset(new AssetReferenceT<Texture>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Common_VFX_ParticleMasks.texAlphaGradient2_png)).WaitForCompletion());
            vision.SetTextureScale(cloud2TexKey, new Vector2(1, -1));
            vision.SetTextureOffset(cloud2TexKey, new Vector2(0, 1.08f));

            vision.SetTexture(remapTexKey, AssetAsyncReferenceManager<Texture>.LoadAsset(remapTex).WaitForCompletion());

            vision.SetVector("_CutoffScroll", new Vector4(0, -1.5f, 0, 0));
            vision.SetFloat(alphaBoostKey, alphaBoost);
            vision.SetFloat("_Cutoff", 0f);
            vision.Specular(0.7f, 9f, false);
            if (smoothShading) vision.SetFloat("_RampInfo", 1);

            return vision;
        }
        private static void CreateGenericElementEffectMaterial()
        {
            genericElementEffectMaterial = new Material(Addressables.LoadAssetAsync<Shader>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Shaders.HGCloudRemap_shader).WaitForCompletion());
            genericElementEffectMaterial.name = "matElementalReactionsElementIconVFX";
            genericElementEffectMaterial.EnableKeyword("CLOUDOFFSET");
            genericElementEffectMaterial.EnableKeyword("USE_CLOUDS");
            genericElementEffectMaterial.EnableKeyword("VERTEXCOLOR");
            genericElementEffectMaterial.EnableKeyword("EMISSIONFROMALBEDO");
            genericElementEffectMaterial.EnableKeyword("_EMISSION");
            genericElementEffectMaterial.SetFloat(boostKey, 5f);
            genericElementEffectMaterial.SetFloat(alphaBoostKey, 3f);
            genericElementEffectMaterial.SetTexture(remapTexKey, AssetAsyncReferenceManager<Texture>.LoadAsset(new AssetReferenceT<Texture>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Common_ColorRamps.texRampDefault_png)).WaitForCompletion());
            genericElementEffectMaterial.SetFloat("_DepthOffset", -5f);
            genericElementEffectMaterial.SetFloat("_ZTest", 8f);
            genericElementEffectMaterial.SetTexture(cloud1TexKey, AssetAsyncReferenceManager<Texture>.LoadAsset(new AssetReferenceT<Texture>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Common_TiledTextures.texCloudDifferenceBW2_png)).WaitForCompletion());
            genericElementEffectMaterial.SetTexture(cloud2TexKey, AssetAsyncReferenceManager<Texture>.LoadAsset(new AssetReferenceT<Texture>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_Common_TiledTextures.texCloudOrganicNormal_png)).WaitForCompletion());
            genericElementEffectMaterial.SetVector("_CutoffScroll", new Vector4(10f, -25f, 0, -10));
        }
        public static Material CreateElementEffectMaterial(Texture icon)
        {
            Material newMat = new Material(genericElementEffectMaterial);
            newMat.SetTexture(mainTexKey, icon);
            return newMat;
        }

        private static void AddAkBank(GameObject prefab, string bodyGUID)
        {
            AssetAsyncReferenceManager<GameObject>.LoadAsset(new AssetReferenceT<GameObject>(bodyGUID)).Completed += x =>
            {
                AkBank bank = prefab.AddComponent<AkBank>();
                AkBank sourceBank = x.Result.GetComponent<AkBank>();
                if (sourceBank)
                {
                    bank.data.WwiseObjectReference = sourceBank.data.WwiseObjectReference;
                }
            };
        }

        [SystemInitializer(typeof(ElementCatalog))]
        public static void AfterElementCatalogReady()
        {
            AddElementLoadoutMenu();
            var bloomSpecialObjectAttributes = Assets.AssetReferences.bloomObject.LoadAssetAsync<GameObject>().WaitForCompletion().GetComponent<SpecialObjectAttributes>();
            bloomSpecialObjectAttributes.damageTypeOverride.SetElement(DefaultElementDefs.dendroElement.index);
            bloomSpecialObjectAttributes.damageTypeOverride.AddModdedDamageType(DamageTypes.elementalReactionDamageType);
            var stellarSwirlDamage = ElementalReactionManager.stellarSwirlProjectilePrefab.GetComponent<ProjectileDamage>();
            stellarSwirlDamage.damageType.SetElement(DefaultElementDefs.cryoElement.index);
            stellarSwirlDamage.damageType.AddModdedDamageType(DamageTypes.elementalReactionDamageType);
            stellarSwirlDamage.damageType.AddModdedDamageType(DamageTypes.stellarDamageType);
        }
        private static void AddElementLoadoutMenu()
        {
            GameObject characterSelectMenu = AssetAsyncReferenceManager<GameObject>.LoadAsset(new AssetReferenceT<GameObject>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_UI.CharacterSelectUIMain_prefab)).WaitForCompletion();
            CharacterSelectController characterSelectController = characterSelectMenu.GetComponent<CharacterSelectController>();
            Array.Resize(ref characterSelectController.primaryColorImages, characterSelectController.primaryColorImages.Length + 1);
            Transform menu = characterSelectMenu.transform.Find("SafeArea/LeftHandPanel (Layer: Main)/SurvivorInfoPanel, Active (Layer: Secondary)");
            Transform headerButtons = menu.Find("SubheaderPanel (Overview, Skills, Loadout)");
            Transform contentPanel = menu.Find("ContentPanel (Overview, Skills, Loadout)");
            GameObject elementButton = GameObject.Instantiate(headerButtons.Find("GenericMenuButton (Loadout)").gameObject);
            elementButton.transform.SetParent(headerButtons, false);
            elementButton.transform.localScale = Vector3.one; // why do unity transforms break so damn hard when parenting anything
            elementButton.transform.localEulerAngles = Vector3.zero;
            elementButton.name = "GenericMenuButton (Elements)";
            elementButton.transform.SetSiblingIndex(4);
            elementButton.GetComponent<LanguageTextMeshController>().token = $"{ElementalReactionsPlugin.PREFIX}LOADOUT_ELEMENTS";
            characterSelectController.primaryColorImages[characterSelectController.primaryColorImages.Length - 1] = elementButton.GetComponent<Image>();

            GameObject elementPanel = GameObject.Instantiate(contentPanel.Find("LoadoutPanel").gameObject);
            elementPanel.transform.SetParent(contentPanel, false);
            elementPanel.transform.localScale = Vector3.one;
            elementPanel.transform.localEulerAngles = Vector3.zero;
            elementPanel.name = "ElementsPanel";
            GameObject.Destroy(elementPanel.GetComponent<LoadoutPanelController>());
            elementPanel.SetActive(false);
            ElementLoadoutPanelController elementPanelController = elementPanel.AddComponent<ElementLoadoutPanelController>();
            elementPanelController.hoverTextDescription = elementPanelController.transform.Find("DescriptionPanel, Loadout/DescriptionPanelContent (Layer: Secondary)/DescriptionText").GetComponent<LanguageTextMeshController>();
            elementPanelController.requiredUILayerKey = menu.GetComponent<UILayerKey>();

            headerButtons.GetComponent<HGHeaderNavigationController>().headers.Add(new HGHeaderNavigationController.Header { 
                headerButton = elementButton.GetComponent<HGButton>(),
                headerName = Language.GetString($"{ElementalReactionsPlugin.PREFIX}LOADOUT_ELEMENTS"),
                tmpHeaderText = elementButton.transform.Find("ButtonText").GetComponent<HGTextMeshProUGUI>(),
                headerRoot = elementPanel,
                AreConsolePlatformsSupported = true,
                isPrimaryPlayerOnly = false
            });
            // not enough vertical room in the menu for this to look good I guess
            elementLoadoutRowUI = PrefabAPI.InstantiateClone(AssetAsyncReferenceManager<GameObject>.LoadAsset(new AssetReferenceT<GameObject>(RoR2BepInExPack.GameAssetPathsBetter.RoR2_Base_UI.Row_prefab)).WaitForCompletion(), "ElementLoadoutRow", false);
            elementLoadoutRowUI.GetComponent<LayoutElement>().preferredHeight = 116;
            var buttonContainer = elementLoadoutRowUI.transform.GetChild(0);
            GameObject.DestroyImmediate(buttonContainer.gameObject.GetComponent<HorizontalLayoutGroup>());
            var buttonGrid = buttonContainer.gameObject.AddComponent<GridLayoutGroup>();
            buttonGrid.cellSize = new Vector2(56f, 56f);
            buttonGrid.childAlignment = TextAnchor.MiddleLeft;
            buttonGrid.padding.left = 128;
            buttonGrid.spacing = new Vector2(0f, 0f);
            GameObject.Destroy(buttonContainer.GetChild(0).gameObject);
        }
        private static void AddNewEffectDef(GameObject effectPrefab)
        {
            AddNewEffectDef(effectPrefab, "");
        }
        private static void AddNewEffectDef(GameObject effectPrefab, string soundName)
        {
            EffectDef newEffectDef = new EffectDef();
            newEffectDef.prefab = effectPrefab;
            newEffectDef.prefabEffectComponent = effectPrefab.GetComponent<EffectComponent>();
            newEffectDef.prefabName = effectPrefab.name;
            newEffectDef.prefabVfxAttributes = effectPrefab.GetComponent<VFXAttributes>();
            newEffectDef.spawnSoundEventName = soundName;

            Content.AddEffectDef(newEffectDef);
        }

        public static class AssetReferences
        {
            public static AssetReferenceT<Sprite> expansionIcon = new AssetReferenceT<Sprite>("64c84609674948a4d80e1fc588a1d8a9");

            public static AssetReferenceT<Sprite> pyroBuffIcon = new AssetReferenceT<Sprite>("0daee0d7c66cf3349a5c729e74a12925");
            public static AssetReferenceT<Sprite> hydroBuffIcon = new AssetReferenceT<Sprite>("7e274e591617cd94f851984046f5c921");
            public static AssetReferenceT<Sprite> electroBuffIcon = new AssetReferenceT<Sprite>("a416b58f4ed2331488afcf4e6eba114f");
            public static AssetReferenceT<Sprite> cryoBuffIcon = new AssetReferenceT<Sprite>("e38221f0cc59ebd4f96bfcc5034fde14");
            public static AssetReferenceT<Sprite> anemoBuffIcon = new AssetReferenceT<Sprite>("2e957546a6b4ecf4088b8cb9a754aaaf");
            public static AssetReferenceT<Sprite> geoBuffIcon = new AssetReferenceT<Sprite>("61c6caa41fc7e8c4abf6534fadeb89b0");
            public static AssetReferenceT<Sprite> dendroBuffIcon = new AssetReferenceT<Sprite>("87b63bb49e9e2fa4f9d2a66665ee07a7");

            public static AssetReferenceT<Sprite> quickenBuffIcon = new AssetReferenceT<Sprite>("fd1a80b8adab48644bde7e4c5d73fd13");
            public static AssetReferenceT<Sprite> superconductBuffIcon = new AssetReferenceT<Sprite>("5fc2055e4d7c33348889a483e5a0df1b");
            public static AssetReferenceT<Sprite> electroChargeBuffIcon = new AssetReferenceT<Sprite>("151966ab1f5e45043ab88e997d14ae7d");
            public static AssetReferenceT<Sprite> burningBuffIcon = new AssetReferenceT<Sprite>("07f9bcdadc51ff54a9482a26f941d757");
            public static AssetReferenceT<Sprite> strongBurningBuffIcon = new AssetReferenceT<Sprite>("9593213da82837b4294c671776203bbf");

            public static AssetReferenceT<Texture> pyroIcon = new("13e481dbe51e4d640ad603f14cb6bfe9");
            public static AssetReferenceT<Texture> hydroIcon = new("3eb8865e5a13b7742b66a47fbdd2aee7");
            public static AssetReferenceT<Texture> electroIcon = new("56c4fbbb5b62cb84abd0f8a9575caf3f");
            public static AssetReferenceT<Texture> cryoIcon = new("9435d25802bf8994a89c7275c9264810");
            public static AssetReferenceT<Texture> anemoIcon = new("38a3562c6487d3d459a11ab8ce19b418");
            public static AssetReferenceT<Texture> geoIcon = new("f972169ff42390a4da00e9b3eb915dbe");
            public static AssetReferenceT<Texture> dendroIcon = new("cdc71ccb0e628c74ba052480a5bc3cd4");

            public static AssetReferenceT<Sprite> physicalSkillIcon = new AssetReferenceT<Sprite>("d4a1b90b0494f41468cc3891bf05e53a");
            public static AssetReferenceT<Sprite> pyroSkillIcon = new AssetReferenceT<Sprite>("dc58e8263293feb4d800d43015d479c5");
            public static AssetReferenceT<Sprite> hydroSkillIcon = new AssetReferenceT<Sprite>("e186d9590b77d8248abd9e77fbbd3f48");
            public static AssetReferenceT<Sprite> electroSkillIcon = new AssetReferenceT<Sprite>("993b4bd8d5b61934f93b53275220256d");
            public static AssetReferenceT<Sprite> cryoSkillIcon = new AssetReferenceT<Sprite>("d5fb27b74cc81cf409874d173f52e728");
            public static AssetReferenceT<Sprite> anemoSkillIcon = new AssetReferenceT<Sprite>("7eee6493b891a1746a05e1b540b4eb4d");
            public static AssetReferenceT<Sprite> geoSkillIcon = new AssetReferenceT<Sprite>("c88d96edd23da354696d9d9d66cd102f");
            public static AssetReferenceT<Sprite> dendroSkillIcon = new AssetReferenceT<Sprite>("4e802f5ad484760438a8692950a15773");

            public static AssetReferenceT<GameObject> genericElementActivatedEffect = new("0dcaf09df2cb8ab4c838c88c6d997a39");
            public static AssetReferenceT<GameObject> genericElementOrbEffect = new("383d58c1367764647bb30cbdd0339ac0");
            public static AssetReferenceT<GameObject> elementEnvironmentScreenEffect = new("55f9388a5a1f5834c9ee3506b9141ba8");

            #region Reactions
            public static AssetReferenceT<GameObject> electroChargeTempVisualEffect = new("11147caefb6967a41ab27574e55d2a88");
            public static AssetReferenceT<GameObject> quickenTempVisualEffect = new("8c00cd5f2a1b86c4ba23ceab51149285");

            public static AssetReferenceT<GameObject> overloadEffect = new("a7c7911aead178a499a9803ee81dd5a3");

            public static AssetReferenceT<GameObject> superconductEffect = new("b2ee9cb3889cd7c4bb620fd72233099a");
            public static AssetReferenceT<GameObject> superconductTempVisualEffect = new("b46ea4e21788bdc418384e2de927414e");

            public static AssetReferenceT<GameObject> swirlEffect = new("7afc921af72c23941980c334193ee394");

            public static AssetReferenceT<GameObject> crystallizeSpawnOrbEffect = new("b71c0d9d0e04e4f42a27e5067bc57920");
            public static AssetReferenceT<GameObject> crystallizePickup = new("677d6b93d9a81fa44b68adbcd2288857");

            public static AssetReferenceT<Sprite> bloomIcon = new("cd5c3c5b432da044d8ab88e45c4ca562");
            public static AssetReferenceT<GameObject> bloomObject = new("3208908270e8db14489bfb68079f0dcd");
            public static AssetReferenceT<Material> bloomMaterial = new("c74a8fba09c05e843afab90abce26e10");
            public static AssetReferenceT<Texture> bloomFresnelMask = new("77d939fda7dde4048a33fccac924a029");
            public static AssetReferenceT<Texture> bloomTransparent = new("ff18c4fae117474409f084cf24b74999");

            public static AssetReferenceT<GameObject> bloomExplosion = new("1a5da254110bef7488484791f3220e83");
            public static AssetReferenceT<GameObject> burgeonExplosion = new("016343dff8c6ed345a37610401ac69b4");
            public static AssetReferenceT<GameObject> hyperbloomOrb = new("84548caf27cac6b44b9f23e11e0c447d");
            #endregion

            #region Items
            #region Common
            public static AssetReferenceT<Material> visionHolderMaterial = new AssetReferenceT<Material>("e3301a4ccd084f4428b3b23e85dc1733");
            public static AssetReferenceT<Texture> glassVFXTexture = new AssetReferenceT<Texture>("a664cb2ff07a9af48835473d1e36bf67");
            #endregion
            #region Delusion
            public static AssetReferenceT<GameObject> delusionPickupModel = new AssetReferenceT<GameObject>("9f3cf544c7630a04fa25214a5197c191");
            public static AssetReferenceT<GameObject> delusionDisplayModel = new AssetReferenceT<GameObject>("79b9b2b62c2a66a439fad33cb020271a");
            public static AssetReferenceT<Texture> delusionLogo = new AssetReferenceT<Texture>("8c75207915d01ff4280ac8f0e15b5aad");
            public static AssetReferenceT<Sprite> delusionItemIcon = new AssetReferenceT<Sprite>("884bdf224e0646e43b6dc1b6a2675c92");

            public static AssetReferenceT<Sprite> delusionPyroItemIcon = new AssetReferenceT<Sprite>("c43b3123149962f4ba691794e52b3e43");
            public static AssetReferenceT<Sprite> delusionHydroItemIcon = new AssetReferenceT<Sprite>("cf1b789b5d942b142bd2ceff8f57f3a7");
            public static AssetReferenceT<Sprite> delusionElectroItemIcon = new AssetReferenceT<Sprite>("6556071d8b734a34c9ed73fe8f085b54");
            public static AssetReferenceT<Sprite> delusionCryoItemIcon = new AssetReferenceT<Sprite>("c18bd1206fb57a545b75e8ebe1277ae4");
            public static AssetReferenceT<Sprite> delusionAnemoItemIcon = new AssetReferenceT<Sprite>("d2783fcd777fdc443b2413bea0a67ee4");
            public static AssetReferenceT<Sprite> delusionGeoItemIcon = new AssetReferenceT<Sprite>("41fc2191bdd38634aa9d5d2f99a338c4");
            public static AssetReferenceT<Sprite> delusionDendroItemIcon = new AssetReferenceT<Sprite>("3bedb54f341b8b448b9c0a1cd9dcdd7b");

            public static AssetReferenceT<Sprite> delusionBuffIcon = new AssetReferenceT<Sprite>("6eea3353a4d395843b4cd63335aa6de1");

            public static AssetReferenceT<GameObject> delusionHitEffect = new("65c647fb4bb695846b19becd2e583081");
            public static AssetReferenceT<Texture> delusionRamp = new("77c55f158f600e048ab3cecb73f7b2b6");
            public static AssetReferenceT<Texture> delusionOrbRamp = new("18f28cc4480fabe408617d74510efcb1");
            #endregion
            #region Instructor's Tea Cup
            public static AssetReferenceT<GameObject> instructorsTeaCupPickupModel = new("b51b42d6d9466d845a1d09da7a916642");
            public static AssetReferenceT<GameObject> instructorsTeaCupDisplayModel = new("aa757ec80808fa94f8b3e34811f93f35");
            public static AssetReferenceT<Material> instructorsTeaCupMaterial = new("21fcdb5cd2cf4b44fa0b04fe96e09702");
            public static AssetReferenceT<Texture> instructorsTeaCupFresnelMask = new("053b6932d6b15d5488c3626eb00c31ec");
            public static AssetReferenceT<Sprite> instructorsTeaCupItemIcon = new("371e6f4214277484c90a8755fa3e42e1");
            #endregion
            #region Moonwheel
            public static AssetReferenceT<GameObject> moonWheelPickupModel = new AssetReferenceT<GameObject>("7e50ea908069f874fac56c93f70a328d");
            public static AssetReferenceT<GameObject> moonWheelDisplayModel = new AssetReferenceT<GameObject>("061359f9d76adfe429aa42f3b25caeb8");
            public static AssetReferenceT<Texture> moonWheelVisionIcon = new("af83aeca078a68443bf1583507eab088");
            public static AssetReferenceT<Texture> moonWheelVisionRamp = new("1f819082df45cdf44b5b8f019b4a90b5");
            public static AssetReferenceT<Sprite> moonWheelItemIcon = new("00f1f0088ad92dc4eb41b80b7aef67f2");
            public static AssetReferenceT<Sprite> elementalMasteryAchievementIcon = new("9547acf0f18b5a547a0533b84299b100");

            public static AssetReferenceT<Texture> lunarVFXSymbol = new("044f325621315c64a8a6b0b7277ff9b3");
            public static AssetReferenceT<Texture> lunarDecal = new("4cff496a700287245a5591fc5f7e1906");

            public static AssetReferenceT<GameObject> lunarChargedLightningEffect = new("558b1898670f29e4f8aba548a3357090");
            public static AssetReferenceT<Sprite> lunarChargeBuffIcon = new("ef41e115d6e9b3b45816e1afb73c5a0f");

            public static AssetReferenceT<GameObject> lunarBloomEffect = new("623c28827e49bf041ade36cdd7cdf922");
            public static AssetReferenceT<Sprite> lunarBloomBuffIcon = new("b14c2afa0ea1ba6449927fb72cbbd016");
            public static AssetReferenceT<Sprite> lunarBloomChargingBuffIcon = new("dc667ee18bd31314a9c85d4ba5590cbf");

            public static AssetReferenceT<GameObject> lunarCrystallizeController = new("151ca516e4a36dc4b9071f8c9957d1e4");
            public static AssetReferenceT<GameObject> lunarCrystallizeActivatedEffect = new("6eb753463343f764385e8aaad94cbecf");
            #endregion
            #region Stellar Linchpin
            public static AssetReferenceT<GameObject> stellarLinchpinPickupModel = new AssetReferenceT<GameObject>("5807aa0e95fb5764ead5d7b371eff270");
            public static AssetReferenceT<GameObject> stellarLinchpinDisplayModel = new AssetReferenceT<GameObject>("6ae8c402fc850084fb4f208fe973f108");
            public static AssetReferenceT<Texture> stellarLinchpinVisionIcon = new("7939116954ccdf140bf5f8da0ee87301");
            public static AssetReferenceT<Texture> stellarLinchpinVisionRamp = new("03cb993ea9c2ea44aa2f3d18e0fcf2ff");
            public static AssetReferenceT<Sprite> stellarLinchpinItemIcon = new("498518fa76b7073429a95fa6f0a90359");

            public static AssetReferenceT<Texture> stellarGlassRamp = new("ec70215390887e14d9ae4f05b50bb1c4");
            public static AssetReferenceT<GameObject> stellarConductFieldEffect = new("ca56d03c9feb98145b5d521a67107a3b");
            public static AssetReferenceT<GameObject> stellarConductDespawnEffect = new("0b3f9079335809c4eaebdd3bf373333b");
            public static AssetReferenceT<Sprite> stellarConductBuffIcon = new("3a98b587b40795d4288d2cceaa468cb0");

            public static AssetReferenceT<GameObject> stellarSwirlVortex1Effect = new("3582f5cfec013a54e8a0deef73c6ee3f");
            public static AssetReferenceT<GameObject> stellarSwirlSpawnEffect = new AssetReferenceT<GameObject>("d8505c0ae546c77469f3c07aaff270fb");
            public static AssetReferenceT<GameObject> stellarSwirlExplosion1 = new AssetReferenceT<GameObject>("a223aeabe95f088448b3a063bd071c08");
            public static AssetReferenceT<GameObject> stellarSwirlExplosion2 = new AssetReferenceT<GameObject>("475207226315fa240a4ff386cb91a008");
            #endregion
            #endregion
        }
    }
}
