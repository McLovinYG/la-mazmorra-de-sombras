#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.UI;

namespace MazmorraDeSombras.EditorTools
{
    public struct MenuPedestalResult
    {
        public Camera MenuCamera;
        public Transform HeroPivot;
        public GameObject PreviewGuerrero;
        public GameObject PreviewMago;
        public GameObject PreviewPicaro;
        public ParticleSystem SwitchParticles;
    }

    /// <summary>
    /// Fábrica procedural de modelos 3D articulados multiparte:
    /// Héroe (Guerrero, Mago, Pícaro), 4 Enemigos únicos y Pedestal 3D del Menú AAA.
    /// </summary>
    public static class ProceduralCharacterFactory
    {
        private struct RigPivots
        {
            public Transform Pelvis, Torso, Cabeza, HombroIzq, HombroDer, PiernaIzq, PiernaDer, Capa;
        }

        private const string BoxingFbxPath = "Assets/Models/Hero/Boxing.fbx";
        private const string BoxingControllerPath = "Assets/Models/Hero/HeroBoxingController.controller";

        private static AnimatorController EnsureBoxingFBXConfigured(out GameObject fbxPrefab)
        {
            fbxPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BoxingFbxPath);
            if (fbxPrefab == null) return null;

            if (AssetImporter.GetAtPath(BoxingFbxPath) is ModelImporter importer)
            {
                bool changed = false;
                if (importer.animationType != ModelImporterAnimationType.Generic)
                {
                    importer.animationType = ModelImporterAnimationType.Generic;
                    changed = true;
                }
                if (!importer.importAnimation)
                {
                    importer.importAnimation = true;
                    changed = true;
                }

                var clips = importer.clipAnimations;
                if (clips == null || clips.Length == 0) clips = importer.defaultClipAnimations;
                if (clips != null && clips.Length > 0)
                {
                    for (int i = 0; i < clips.Length; i++)
                    {
                        if (!clips[i].loopTime)
                        {
                            clips[i].loopTime = true;
                            changed = true;
                        }
                    }
                    importer.clipAnimations = clips;
                }

                if (changed)
                {
                    importer.SaveAndReimport();
                    fbxPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BoxingFbxPath);
                }
            }

            // Extraer el AnimationClip embebido de Boxing.fbx
            AnimationClip boxingClip = null;
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(BoxingFbxPath))
            {
                if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                {
                    boxingClip = clip;
                    break;
                }
            }

            // Crear/actualizar AnimatorController con estado Idle + Attack (Boxing)
            var controller = AnimatorController.CreateAnimatorControllerAtPath(BoxingControllerPath);
            controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);

            var rootSm = controller.layers[0].stateMachine;
            var idleState = rootSm.AddState("Boxing_Guard");
            idleState.motion = boxingClip;
            idleState.speed = 0.55f;

            var atkState = rootSm.AddState("Boxing_Attack");
            atkState.motion = boxingClip;
            atkState.speed = 1.45f;

            var toAtk = idleState.AddTransition(atkState);
            toAtk.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
            toAtk.hasExitTime = false;
            toAtk.duration = 0.1f;

            var backToIdle = atkState.AddTransition(idleState);
            backToIdle.hasExitTime = true;
            backToIdle.exitTime = 0.9f;
            backToIdle.duration = 0.15f;

            AssetDatabase.SaveAssets();
            return controller;
        }

        private static GameObject InstantiateNormalizedFBXHero(
            Transform parent, string name, GameObject fbxPrefab, AnimatorController controller, Material overrideMat)
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(fbxPrefab);
            inst.name = name;
            inst.transform.SetParent(parent, false);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one;

            // Normalizar altura a 1.8m exactos para coincidir con el CharacterController
            var renderers = inst.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length > 0)
            {
                Bounds b = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
                if (b.size.y > 0.01f)
                {
                    float scale = 1.8f / b.size.y;
                    inst.transform.localScale = Vector3.one * scale;
                    inst.transform.localPosition = new Vector3(0f, -b.min.y * scale, 0f);
                }

                if (overrideMat != null)
                {
                    foreach (var r in renderers)
                    {
                        if (r is SkinnedMeshRenderer || r is MeshRenderer)
                            r.sharedMaterial = overrideMat;
                    }
                }
            }

            var animator = inst.GetComponent<Animator>();
            if (animator == null) animator = inst.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            return inst;
        }

        public static GameObject BuildHeroWithAllClasses(Vector3 position, Dictionary<string, Material> mats)
        {
            var root = new GameObject("Heroe_Jugador");
            root.transform.position = position;

            var controller = EnsureBoxingFBXConfigured(out GameObject fbxPrefab);
            if (fbxPrefab != null && controller != null)
            {
                var fbxHero = InstantiateNormalizedFBXHero(root.transform, "Heroe_FBX_Boxing", fbxPrefab, controller, mats["Mat_SteelBrushed"]);
                var anim = root.AddComponent<ProceduralAnimator>();
                var so = new SerializedObject(anim);
                so.FindProperty("animatorFBX").objectReferenceValue = fbxHero.GetComponent<Animator>();
                var rends = fbxHero.GetComponentsInChildren<Renderer>(true);
                var rProp = so.FindProperty("renderersFBX");
                rProp.arraySize = rends.Length;
                for (int i = 0; i < rends.Length; i++)
                    rProp.GetArrayElementAtIndex(i).objectReferenceValue = rends[i];
                so.ApplyModifiedPropertiesWithoutUndo();
                return root;
            }

            var visGuerrero = BuildWarriorRig(root.transform, "Visual_GUERRERO", mats, out RigPivots gPivots);
            var visMago = BuildMageRig(root.transform, "Visual_MAGO", mats, out _);
            var visPicaro = BuildRogueRig(root.transform, "Visual_PICARO", mats, out _);

            visMago.SetActive(false);
            visPicaro.SetActive(false);

            var animProc = root.AddComponent<ProceduralAnimator>();
            WireAnimatorPivots(animProc, gPivots, false, visGuerrero, visMago, visPicaro);
            return root;
        }

        public static MenuPedestalResult BuildPreviewPedestal(Vector3 stageOrigin, Dictionary<string, Material> mats)
        {
            var stage = new GameObject("Menu_Pedestal_Stage");
            stage.transform.position = stageOrigin;

            // Suelo oscuro y pedestal escalonado de mármol
            CreatePart(PrimitiveType.Cylinder, "Base_Escenario", stage.transform, new Vector3(0, -0.25f, 0), new Vector3(9f, 0.25f, 9f), mats["Mat_StoneFloor"]);
            CreatePart(PrimitiveType.Cylinder, "Pedestal_Inferior", stage.transform, new Vector3(0, 0.2f, 0), new Vector3(3.2f, 0.2f, 3.2f), mats["Mat_PedestalStone"]);
            CreatePart(PrimitiveType.Cylinder, "Pedestal_Superior", stage.transform, new Vector3(0, 0.45f, 0), new Vector3(2.4f, 0.12f, 2.4f), mats["Mat_GoldTrim"]);

            // Arco de fondo con columnas
            CreatePart(PrimitiveType.Cylinder, "Col_Izq", stage.transform, new Vector3(-2.6f, 2.5f, 2.2f), new Vector3(0.75f, 2.6f, 0.75f), mats["Mat_DungeonWall"]);
            CreatePart(PrimitiveType.Cylinder, "Col_Der", stage.transform, new Vector3(2.6f, 2.5f, 2.2f), new Vector3(0.75f, 2.6f, 0.75f), mats["Mat_DungeonWall"]);

            // Dos antorchas cálidas flanqueando el pedestal
            CreatePedestalTorch(stage.transform, new Vector3(-2.1f, 2.6f, 1.5f), mats["Mat_TorchFlame"]);
            CreatePedestalTorch(stage.transform, new Vector3(2.1f, 2.6f, 1.5f), mats["Mat_TorchFlame"]);

            // Luz de recorte azulada trasera
            var rimGO = new GameObject("RimLight_Pedestal");
            rimGO.transform.SetParent(stage.transform, false);
            rimGO.transform.localPosition = new Vector3(0f, 3.4f, 2.8f);
            var rim = rimGO.AddComponent<Light>();
            rim.type = LightType.Point;
            rim.color = new Color(0.38f, 0.55f, 1f);
            rim.intensity = 3.2f;
            rim.range = 10f;

            // Partículas ambientales de brasas
            CreateAmbientParticles(stage.transform, new Vector3(0, 0.8f, 0), new Color(1f, 0.55f, 0.15f, 0.75f), 2.5f, 16f);

            // Pivot rotatorio del héroe sobre el pedestal
            var pivot = new GameObject("Pedestal_HeroPivot").transform;
            pivot.SetParent(stage.transform, false);
            pivot.localPosition = new Vector3(0f, 0.57f, 0f);
            pivot.localRotation = Quaternion.Euler(0f, 180f, 0f);

            GameObject prevG, prevM, prevP;
            var boxingCtrl = EnsureBoxingFBXConfigured(out GameObject boxingFbx);
            if (boxingFbx != null && boxingCtrl != null)
            {
                prevG = InstantiateNormalizedFBXHero(pivot, "Preview_GUERRERO", boxingFbx, boxingCtrl, mats["Mat_SteelBrushed"]);
                prevM = InstantiateNormalizedFBXHero(pivot, "Preview_MAGO", boxingFbx, boxingCtrl, mats["Mat_MageRobe"]);
                prevP = InstantiateNormalizedFBXHero(pivot, "Preview_PICARO", boxingFbx, boxingCtrl, mats["Mat_DarkLeather"]);
                prevM.SetActive(false);
                prevP.SetActive(false);
            }
            else
            {
                prevG = BuildWarriorRig(pivot, "Preview_GUERRERO", mats, out RigPivots gp);
                var animG = prevG.AddComponent<ProceduralAnimator>();
                WireAnimatorPivots(animG, gp, false);

                prevM = BuildMageRig(pivot, "Preview_MAGO", mats, out RigPivots mp);
                var animM = prevM.AddComponent<ProceduralAnimator>();
                WireAnimatorPivots(animM, mp, false);
                prevM.SetActive(false);

                prevP = BuildRogueRig(pivot, "Preview_PICARO", mats, out RigPivots pp);
                var animP = prevP.AddComponent<ProceduralAnimator>();
                WireAnimatorPivots(animP, pp, false);
                prevP.SetActive(false);
            }

            // Partículas de destello al cambiar de clase
            var burstGO = new GameObject("VFX_ClassSwitch");
            burstGO.transform.SetParent(pivot, false);
            burstGO.transform.localPosition = new Vector3(0f, 1.0f, 0f);
            var burstPS = burstGO.AddComponent<ParticleSystem>();
            var bm = burstPS.main;
            bm.loop = false;
            bm.playOnAwake = false;
            bm.duration = 0.7f;
            bm.startLifetime = 0.55f;
            bm.startSpeed = 2.6f;
            bm.startSize = 0.16f;
            bm.startColor = new Color(1f, 0.82f, 0.28f, 0.95f);
            var be = burstPS.emission;
            be.rateOverTime = 0f;
            be.SetBursts(new[] { new ParticleSystem.Burst(0f, 28) });
            var bs = burstPS.shape;
            bs.shapeType = ParticleSystemShapeType.Sphere;
            bs.radius = 0.55f;

            // MenuCamera encuadrando al héroe en la mitad derecha de la pantalla
            var camGO = new GameObject("MenuCamera");
            camGO.transform.SetParent(stage.transform, false);
            camGO.transform.localPosition = new Vector3(-1.35f, 2.05f, -4.3f);
            camGO.transform.LookAt(stageOrigin + new Vector3(-0.95f, 1.55f, 0f));
            var menuCam = camGO.AddComponent<Camera>();
            menuCam.clearFlags = CameraClearFlags.SolidColor;
            menuCam.backgroundColor = new Color(0.04f, 0.045f, 0.07f);
            menuCam.fieldOfView = 42f;

            return new MenuPedestalResult
            {
                MenuCamera = menuCam,
                HeroPivot = pivot,
                PreviewGuerrero = prevG,
                PreviewMago = prevM,
                PreviewPicaro = prevP,
                SwitchParticles = burstPS
            };
        }

        // --- RIGS DE CLASES DEL HÉROE ---
        private static GameObject BuildWarriorRig(Transform parent, string name, Dictionary<string, Material> mats, out RigPivots p)
        {
            var root = CreateSkeletonHierarchy(parent, name, 0.95f, out p);

            // Piernas acorazadas
            CreatePart(PrimitiveType.Capsule, "MusloIzq", p.PiernaIzq, new Vector3(0, -0.45f, 0), new Vector3(0.28f, 0.45f, 0.28f), mats["Mat_SteelBrushed"]);
            CreatePart(PrimitiveType.Capsule, "MusloDer", p.PiernaDer, new Vector3(0, -0.45f, 0), new Vector3(0.28f, 0.45f, 0.28f), mats["Mat_SteelBrushed"]);

            // Torso armadura pesada + peto dorado
            CreatePart(PrimitiveType.Cube, "Coraza", p.Torso, new Vector3(0, 0.36f, 0), new Vector3(0.72f, 0.72f, 0.44f), mats["Mat_SteelBrushed"]);
            CreatePart(PrimitiveType.Cube, "RibetePecho", p.Torso, new Vector3(0, 0.42f, 0.23f), new Vector3(0.42f, 0.35f, 0.06f), mats["Mat_GoldTrim"]);

            // Yelmo con visera luminosa
            CreatePart(PrimitiveType.Cube, "Yelmo", p.Cabeza, new Vector3(0, 0.24f, 0), new Vector3(0.42f, 0.44f, 0.44f), mats["Mat_SteelBrushed"]);
            CreatePart(PrimitiveType.Cube, "CrestaYelmo", p.Cabeza, new Vector3(0, 0.49f, 0), new Vector3(0.10f, 0.16f, 0.46f), mats["Mat_GoldTrim"]);
            CreatePart(PrimitiveType.Cube, "Visera", p.Cabeza, new Vector3(0, 0.24f, 0.22f), new Vector3(0.32f, 0.08f, 0.05f), mats["Mat_EyeCyanGlow"]);

            // Hombreras anchas + brazos + escudo heráldico + espada ancha
            CreatePart(PrimitiveType.Sphere, "HombreraIzq", p.HombroIzq, Vector3.zero, new Vector3(0.38f, 0.30f, 0.38f), mats["Mat_GoldTrim"]);
            CreatePart(PrimitiveType.Capsule, "BrazoIzq", p.HombroIzq, new Vector3(0, -0.35f, 0), new Vector3(0.22f, 0.36f, 0.22f), mats["Mat_SteelBrushed"]);
            CreatePart(PrimitiveType.Cube, "Escudo", p.HombroIzq, new Vector3(-0.18f, -0.42f, 0.22f), new Vector3(0.12f, 0.85f, 0.62f), mats["Mat_SteelBrushed"]);
            CreatePart(PrimitiveType.Cube, "EmblemaEscudo", p.HombroIzq, new Vector3(-0.24f, -0.42f, 0.22f), new Vector3(0.05f, 0.45f, 0.30f), mats["Mat_GoldTrim"]);

            CreatePart(PrimitiveType.Sphere, "HombreraDer", p.HombroDer, Vector3.zero, new Vector3(0.38f, 0.30f, 0.38f), mats["Mat_GoldTrim"]);
            CreatePart(PrimitiveType.Capsule, "BrazoDer", p.HombroDer, new Vector3(0, -0.35f, 0), new Vector3(0.22f, 0.36f, 0.22f), mats["Mat_SteelBrushed"]);
            CreatePart(PrimitiveType.Cube, "Empunadura", p.HombroDer, new Vector3(0.05f, -0.58f, 0.24f), new Vector3(0.26f, 0.08f, 0.08f), mats["Mat_GoldTrim"]);
            CreatePart(PrimitiveType.Cube, "HojaEspada", p.HombroDer, new Vector3(0.05f, -0.58f, 0.85f), new Vector3(0.10f, 0.12f, 1.15f), mats["Mat_SteelBrushed"]);

            // Capa carmesí
            CreatePart(PrimitiveType.Cube, "MallaCapa", p.Capa, new Vector3(0, -0.58f, -0.05f), new Vector3(0.68f, 1.15f, 0.06f), mats["Mat_CrimsonCape"]);
            return root;
        }

        private static GameObject BuildMageRig(Transform parent, string name, Dictionary<string, Material> mats, out RigPivots p)
        {
            var root = CreateSkeletonHierarchy(parent, name, 0.95f, out p);

            // Túnica inferior larga
            CreatePart(PrimitiveType.Cylinder, "TunicaBase", p.Pelvis, new Vector3(0, -0.42f, 0), new Vector3(0.62f, 0.50f, 0.62f), mats["Mat_MageRobe"]);
            CreatePart(PrimitiveType.Cube, "TorsoTunica", p.Torso, new Vector3(0, 0.36f, 0), new Vector3(0.58f, 0.72f, 0.38f), mats["Mat_MageRobe"]);
            CreatePart(PrimitiveType.Cube, "CuelloAlto", p.Torso, new Vector3(0, 0.68f, -0.10f), new Vector3(0.56f, 0.26f, 0.22f), mats["Mat_GoldTrim"]);

            // Capucha + sombrero puntiagudo + ojos arcanos
            CreatePart(PrimitiveType.Sphere, "CabezaMago", p.Cabeza, new Vector3(0, 0.22f, 0), new Vector3(0.36f, 0.38f, 0.36f), mats["Mat_DarkLeather"]);
            CreatePart(PrimitiveType.Cylinder, "AlaSombrero", p.Cabeza, new Vector3(0, 0.39f, 0), new Vector3(0.75f, 0.04f, 0.75f), mats["Mat_MageRobe"]);
            CreatePart(PrimitiveType.Cube, "ConoSombrero", p.Cabeza, new Vector3(0, 0.65f, -0.04f), new Vector3(0.34f, 0.50f, 0.34f), mats["Mat_MageRobe"]);
            CreatePart(PrimitiveType.Sphere, "OjoIzq", p.Cabeza, new Vector3(-0.08f, 0.24f, 0.17f), Vector3.one * 0.06f, mats["Mat_MageCrystal"]);
            CreatePart(PrimitiveType.Sphere, "OjoDer", p.Cabeza, new Vector3(0.08f, 0.24f, 0.17f), Vector3.one * 0.06f, mats["Mat_MageCrystal"]);

            // Brazos + báculo con cristal flotante + partículas arcanas
            CreatePart(PrimitiveType.Sphere, "HombreraRunicaI", p.HombroIzq, Vector3.zero, new Vector3(0.30f, 0.24f, 0.30f), mats["Mat_GoldTrim"]);
            CreatePart(PrimitiveType.Capsule, "MangaIzq", p.HombroIzq, new Vector3(0, -0.34f, 0), new Vector3(0.20f, 0.35f, 0.20f), mats["Mat_MageRobe"]);

            CreatePart(PrimitiveType.Sphere, "HombreraRunicaD", p.HombroDer, Vector3.zero, new Vector3(0.30f, 0.24f, 0.30f), mats["Mat_GoldTrim"]);
            CreatePart(PrimitiveType.Capsule, "MangaDer", p.HombroDer, new Vector3(0, -0.34f, 0), new Vector3(0.20f, 0.35f, 0.20f), mats["Mat_MageRobe"]);
            CreatePart(PrimitiveType.Cylinder, "Baculo", p.HombroDer, new Vector3(0.06f, -0.10f, 0.32f), new Vector3(0.07f, 1.05f, 0.07f), mats["Mat_DoorWood"]);
            var crystal = CreatePart(PrimitiveType.Cube, "CristalArcano", p.HombroDer, new Vector3(0.06f, 1.08f, 0.32f), new Vector3(0.24f, 0.32f, 0.24f), mats["Mat_MageCrystal"]);
            crystal.transform.localRotation = Quaternion.Euler(45f, 45f, 0f);
            CreateAmbientParticles(crystal.transform, Vector3.zero, new Color(0.45f, 0.72f, 1f, 0.9f), 0.35f, 12f);

            CreatePart(PrimitiveType.Cube, "CapaMago", p.Capa, new Vector3(0, -0.58f, -0.05f), new Vector3(0.60f, 1.15f, 0.05f), mats["Mat_MageRobe"]);
            return root;
        }

        private static GameObject BuildRogueRig(Transform parent, string name, Dictionary<string, Material> mats, out RigPivots p)
        {
            var root = CreateSkeletonHierarchy(parent, name, 0.92f, out p);

            CreatePart(PrimitiveType.Capsule, "PiernaI", p.PiernaIzq, new Vector3(0, -0.44f, 0), new Vector3(0.22f, 0.44f, 0.22f), mats["Mat_DarkLeather"]);
            CreatePart(PrimitiveType.Capsule, "PiernaD", p.PiernaDer, new Vector3(0, -0.44f, 0), new Vector3(0.22f, 0.44f, 0.22f), mats["Mat_DarkLeather"]);

            CreatePart(PrimitiveType.Cube, "ChalecoCuero", p.Torso, new Vector3(0, 0.35f, 0), new Vector3(0.56f, 0.68f, 0.34f), mats["Mat_DarkLeather"]);
            CreatePart(PrimitiveType.Cube, "Capucha", p.Cabeza, new Vector3(0, 0.24f, -0.02f), new Vector3(0.40f, 0.42f, 0.44f), mats["Mat_DarkLeather"]);
            CreatePart(PrimitiveType.Sphere, "OjoEsmeraldaI", p.Cabeza, new Vector3(-0.08f, 0.24f, 0.21f), Vector3.one * 0.06f, mats["Mat_RogueEmerald"]);
            CreatePart(PrimitiveType.Sphere, "OjoEsmeraldaD", p.Cabeza, new Vector3(0.08f, 0.24f, 0.21f), Vector3.one * 0.06f, mats["Mat_RogueEmerald"]);

            // Dagas gemelas
            CreatePart(PrimitiveType.Capsule, "BrazoI", p.HombroIzq, new Vector3(0, -0.32f, 0), new Vector3(0.18f, 0.34f, 0.18f), mats["Mat_DarkLeather"]);
            CreatePart(PrimitiveType.Cube, "DagaIzq", p.HombroIzq, new Vector3(0, -0.55f, 0.38f), new Vector3(0.06f, 0.08f, 0.65f), mats["Mat_SteelBrushed"]);

            CreatePart(PrimitiveType.Capsule, "BrazoD", p.HombroDer, new Vector3(0, -0.32f, 0), new Vector3(0.18f, 0.34f, 0.18f), mats["Mat_DarkLeather"]);
            CreatePart(PrimitiveType.Cube, "DagaDer", p.HombroDer, new Vector3(0, -0.55f, 0.38f), new Vector3(0.06f, 0.08f, 0.65f), mats["Mat_SteelBrushed"]);

            // Bufanda/capa corta
            CreatePart(PrimitiveType.Cube, "CapaCorta", p.Capa, new Vector3(0, -0.36f, -0.04f), new Vector3(0.52f, 0.70f, 0.05f), mats["Mat_DarkLeather"]);
            return root;
        }

        // --- 4 ENEMIGOS ARTICULADOS ---
        public static EnemyEntity BuildSkeletonEnemy(Transform parent, int id, int salaId, string nombre, int hp, Vector3 pos, Dictionary<string, Material> mats)
        {
            var go = CreateSkeletonHierarchy(parent, $"Enemigo_{id}_Esqueleto_Vigilante", 0.92f, out RigPivots p);
            go.transform.position = pos;

            // Costillas separadas + columna
            CreatePart(PrimitiveType.Cylinder, "Columna", p.Torso, new Vector3(0, 0.35f, 0), new Vector3(0.10f, 0.35f, 0.10f), mats["Mat_BoneCracked"]);
            for (int i = 0; i < 4; i++)
                CreatePart(PrimitiveType.Cube, $"Costilla_{i}", p.Torso, new Vector3(0, 0.16f + i * 0.14f, 0), new Vector3(0.52f, 0.06f, 0.28f), mats["Mat_BoneCracked"]);

            // Cráneo + cuencas rojas emisivas
            CreatePart(PrimitiveType.Sphere, "Craneo", p.Cabeza, new Vector3(0, 0.24f, 0), new Vector3(0.38f, 0.42f, 0.38f), mats["Mat_BoneCracked"]);
            CreatePart(PrimitiveType.Sphere, "OjoRojoI", p.Cabeza, new Vector3(-0.08f, 0.25f, 0.17f), Vector3.one * 0.07f, mats["Mat_EyeRedGlow"]);
            CreatePart(PrimitiveType.Sphere, "OjoRojoD", p.Cabeza, new Vector3(0.08f, 0.25f, 0.17f), Vector3.one * 0.07f, mats["Mat_EyeRedGlow"]);

            // Extremidades delgadas de hueso + escudo roto + espada oxidada
            CreatePart(PrimitiveType.Cylinder, "FemurI", p.PiernaIzq, new Vector3(0, -0.44f, 0), new Vector3(0.10f, 0.44f, 0.10f), mats["Mat_BoneCracked"]);
            CreatePart(PrimitiveType.Cylinder, "FemurD", p.PiernaDer, new Vector3(0, -0.44f, 0), new Vector3(0.10f, 0.44f, 0.10f), mats["Mat_BoneCracked"]);
            CreatePart(PrimitiveType.Cylinder, "BrazoHuesoI", p.HombroIzq, new Vector3(0, -0.34f, 0), new Vector3(0.09f, 0.34f, 0.09f), mats["Mat_BoneCracked"]);
            CreatePart(PrimitiveType.Cube, "EscudoRoto", p.HombroIzq, new Vector3(-0.14f, -0.38f, 0.18f), new Vector3(0.08f, 0.65f, 0.50f), mats["Mat_RustyIron"]);
            CreatePart(PrimitiveType.Cylinder, "BrazoHuesoD", p.HombroDer, new Vector3(0, -0.34f, 0), new Vector3(0.09f, 0.34f, 0.09f), mats["Mat_BoneCracked"]);
            CreatePart(PrimitiveType.Cube, "EspadaOxidada", p.HombroDer, new Vector3(0, -0.52f, 0.58f), new Vector3(0.07f, 0.10f, 0.95f), mats["Mat_RustyIron"]);

            return AttachEnemyComponents(go, p, false, id, salaId, nombre, hp, 2.35f);
        }

        public static EnemyEntity BuildOrcEnemy(Transform parent, int id, int salaId, string nombre, int hp, Vector3 pos, Dictionary<string, Material> mats)
        {
            var go = CreateSkeletonHierarchy(parent, $"Enemigo_{id}_Orco_Guardian", 1.08f, out RigPivots p);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(1.28f, 1.22f, 1.28f);

            // Cuerpo ancho y musculoso encorvado
            p.Torso.localRotation = Quaternion.Euler(14f, 0f, 0f);
            CreatePart(PrimitiveType.Cube, "TorsoOrco", p.Torso, new Vector3(0, 0.38f, 0), new Vector3(0.92f, 0.78f, 0.56f), mats["Mat_OrcSkin"]);
            CreatePart(PrimitiveType.Cube, "CabezaOrco", p.Cabeza, new Vector3(0, 0.22f, 0.08f), new Vector3(0.46f, 0.44f, 0.46f), mats["Mat_OrcSkin"]);
            // Colmillos blancos
            CreatePart(PrimitiveType.Cube, "ColmilloI", p.Cabeza, new Vector3(-0.11f, 0.12f, 0.24f), new Vector3(0.06f, 0.14f, 0.06f), mats["Mat_BoneCracked"]);
            CreatePart(PrimitiveType.Cube, "ColmilloD", p.Cabeza, new Vector3(0.11f, 0.12f, 0.24f), new Vector3(0.06f, 0.14f, 0.06f), mats["Mat_BoneCracked"]);
            CreatePart(PrimitiveType.Sphere, "OjoOrcoI", p.Cabeza, new Vector3(-0.10f, 0.28f, 0.23f), Vector3.one * 0.06f, mats["Mat_EyeRedGlow"]);
            CreatePart(PrimitiveType.Sphere, "OjoOrcoD", p.Cabeza, new Vector3(0.10f, 0.28f, 0.23f), Vector3.one * 0.06f, mats["Mat_EyeRedGlow"]);

            // Piernas y brazos robustos + hombrera con púas + hacha pesada
            CreatePart(PrimitiveType.Capsule, "PiernaOrcoI", p.PiernaIzq, new Vector3(0, -0.45f, 0), new Vector3(0.32f, 0.46f, 0.32f), mats["Mat_DarkLeather"]);
            CreatePart(PrimitiveType.Capsule, "PiernaOrcoD", p.PiernaDer, new Vector3(0, -0.45f, 0), new Vector3(0.32f, 0.46f, 0.32f), mats["Mat_DarkLeather"]);

            CreatePart(PrimitiveType.Sphere, "HombreraPuas", p.HombroIzq, Vector3.zero, new Vector3(0.45f, 0.36f, 0.45f), mats["Mat_RustyIron"]);
            CreatePart(PrimitiveType.Capsule, "BrazoOrcoI", p.HombroIzq, new Vector3(0, -0.38f, 0), new Vector3(0.28f, 0.40f, 0.28f), mats["Mat_OrcSkin"]);
            CreatePart(PrimitiveType.Capsule, "BrazoOrcoD", p.HombroDer, new Vector3(0, -0.38f, 0), new Vector3(0.28f, 0.40f, 0.28f), mats["Mat_OrcSkin"]);

            CreatePart(PrimitiveType.Cylinder, "MangoHacha", p.HombroDer, new Vector3(0, -0.45f, 0.55f), new Vector3(0.08f, 0.85f, 0.08f), mats["Mat_DoorWood"]).transform.localRotation = Quaternion.Euler(90, 0, 0);
            CreatePart(PrimitiveType.Cube, "FiloHacha", p.HombroDer, new Vector3(0, -0.45f, 1.15f), new Vector3(0.10f, 0.55f, 0.45f), mats["Mat_SteelBrushed"]);

            return AttachEnemyComponents(go, p, false, id, salaId, nombre, hp, 2.75f);
        }

        public static EnemyEntity BuildWraithEnemy(Transform parent, int id, int salaId, string nombre, int hp, Vector3 pos, Dictionary<string, Material> mats)
        {
            var go = CreateSkeletonHierarchy(parent, $"Enemigo_{id}_Espectro_Sombrio", 1.25f, out RigPivots p);
            go.transform.position = pos;

            // Túnica fantasmal flotante (sin piernas)
            CreatePart(PrimitiveType.Cylinder, "ColaEspectral", p.Pelvis, new Vector3(0, -0.35f, 0), new Vector3(0.55f, 0.45f, 0.55f), mats["Mat_WraithGhost"]);
            CreatePart(PrimitiveType.Cube, "TorsoEspectral", p.Torso, new Vector3(0, 0.38f, 0), new Vector3(0.62f, 0.78f, 0.36f), mats["Mat_WraithGhost"]);
            CreatePart(PrimitiveType.Cube, "CapuchaEspectral", p.Cabeza, new Vector3(0, 0.24f, 0), new Vector3(0.44f, 0.48f, 0.46f), mats["Mat_WraithGhost"]);
            CreatePart(PrimitiveType.Sphere, "OjoCianI", p.Cabeza, new Vector3(-0.09f, 0.25f, 0.22f), Vector3.one * 0.08f, mats["Mat_EyeCyanGlow"]);
            CreatePart(PrimitiveType.Sphere, "OjoCianD", p.Cabeza, new Vector3(0.09f, 0.25f, 0.22f), Vector3.one * 0.08f, mats["Mat_EyeCyanGlow"]);

            // Brazos largos con garras
            CreatePart(PrimitiveType.Cylinder, "BrazoGarraI", p.HombroIzq, new Vector3(0, -0.42f, 0.16f), new Vector3(0.12f, 0.48f, 0.12f), mats["Mat_WraithGhost"]);
            CreatePart(PrimitiveType.Cylinder, "BrazoGarraD", p.HombroDer, new Vector3(0, -0.42f, 0.16f), new Vector3(0.12f, 0.48f, 0.12f), mats["Mat_WraithGhost"]);

            // Partículas de humo espectral
            CreateAmbientParticles(go.transform, new Vector3(0, 1.0f, 0), new Color(0.22f, 0.85f, 1f, 0.65f), 0.75f, 18f);

            return AttachEnemyComponents(go, p, true, id, salaId, nombre, hp, 2.7f);
        }

        public static EnemyEntity BuildCursedKnightEnemy(Transform parent, int id, int salaId, string nombre, int hp, Vector3 pos, Dictionary<string, Material> mats)
        {
            var go = CreateSkeletonHierarchy(parent, $"Enemigo_{id}_Caballero_Maldito", 1.15f, out RigPivots p);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(1.35f, 1.38f, 1.35f);

            // Armadura gótica negra
            CreatePart(PrimitiveType.Capsule, "PiernaNegraI", p.PiernaIzq, new Vector3(0, -0.46f, 0), new Vector3(0.30f, 0.48f, 0.30f), mats["Mat_KnightBlackArmor"]);
            CreatePart(PrimitiveType.Capsule, "PiernaNegraD", p.PiernaDer, new Vector3(0, -0.46f, 0), new Vector3(0.30f, 0.48f, 0.30f), mats["Mat_KnightBlackArmor"]);
            CreatePart(PrimitiveType.Cube, "CorazaGotica", p.Torso, new Vector3(0, 0.40f, 0), new Vector3(0.84f, 0.82f, 0.50f), mats["Mat_KnightBlackArmor"]);
            CreatePart(PrimitiveType.Cube, "RunaPecho", p.Torso, new Vector3(0, 0.42f, 0.26f), new Vector3(0.16f, 0.48f, 0.05f), mats["Mat_KnightRuneRed"]);

            // Yelmo con cuernos metálicos
            CreatePart(PrimitiveType.Cube, "YelmoNegro", p.Cabeza, new Vector3(0, 0.26f, 0), new Vector3(0.44f, 0.48f, 0.46f), mats["Mat_KnightBlackArmor"]);
            CreatePart(PrimitiveType.Cube, "ViseraRoja", p.Cabeza, new Vector3(0, 0.26f, 0.24f), new Vector3(0.32f, 0.09f, 0.05f), mats["Mat_EyeRedGlow"]);
            CreatePart(PrimitiveType.Cylinder, "CuernoI", p.Cabeza, new Vector3(-0.26f, 0.52f, 0), new Vector3(0.08f, 0.26f, 0.08f), mats["Mat_SteelBrushed"]).transform.localRotation = Quaternion.Euler(0, 0, 28);
            CreatePart(PrimitiveType.Cylinder, "CuernoD", p.Cabeza, new Vector3(0.26f, 0.52f, 0), new Vector3(0.08f, 0.26f, 0.08f), mats["Mat_SteelBrushed"]).transform.localRotation = Quaternion.Euler(0, 0, -28);

            // Hombreras + mandoble gigante con runas rojas incandescentes
            CreatePart(PrimitiveType.Sphere, "HombreraNegraI", p.HombroIzq, Vector3.zero, new Vector3(0.44f, 0.34f, 0.44f), mats["Mat_KnightBlackArmor"]);
            CreatePart(PrimitiveType.Capsule, "BrazoNegroI", p.HombroIzq, new Vector3(0, -0.38f, 0), new Vector3(0.24f, 0.40f, 0.24f), mats["Mat_KnightBlackArmor"]);
            CreatePart(PrimitiveType.Sphere, "HombreraNegraD", p.HombroDer, Vector3.zero, new Vector3(0.44f, 0.34f, 0.44f), mats["Mat_KnightBlackArmor"]);
            CreatePart(PrimitiveType.Capsule, "BrazoNegroD", p.HombroDer, new Vector3(0, -0.38f, 0), new Vector3(0.24f, 0.40f, 0.24f), mats["Mat_KnightBlackArmor"]);

            CreatePart(PrimitiveType.Cube, "MandobleHoja", p.HombroDer, new Vector3(0.06f, -0.58f, 1.05f), new Vector3(0.14f, 0.16f, 1.65f), mats["Mat_KnightBlackArmor"]);
            CreatePart(PrimitiveType.Cube, "MandobleRuna", p.HombroDer, new Vector3(0.06f, -0.58f, 1.05f), new Vector3(0.16f, 0.05f, 1.35f), mats["Mat_KnightRuneRed"]);

            // Capa desgarrada púrpura + aura de brasas
            CreatePart(PrimitiveType.Cube, "CapaPurpura", p.Capa, new Vector3(0, -0.68f, -0.06f), new Vector3(0.78f, 1.35f, 0.06f), mats["Mat_KnightPurpleCape"]);
            CreateAmbientParticles(go.transform, new Vector3(0, 1.2f, 0), new Color(1f, 0.25f, 0.08f, 0.85f), 0.9f, 20f);

            return AttachEnemyComponents(go, p, false, id, salaId, nombre, hp, 3.1f);
        }

        // --- HELPERS ---
        private static GameObject CreateSkeletonHierarchy(Transform parent, string name, float pelvisHeight, out RigPivots p)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);

            p.Pelvis = CreatePivot("Pelvis", root.transform, new Vector3(0f, pelvisHeight, 0f));
            p.Torso = CreatePivot("Torso", p.Pelvis, new Vector3(0f, 0.12f, 0f));
            p.Cabeza = CreatePivot("Cabeza", p.Torso, new Vector3(0f, 0.72f, 0f));
            p.HombroIzq = CreatePivot("HombroIzq", p.Torso, new Vector3(-0.46f, 0.62f, 0f));
            p.HombroDer = CreatePivot("HombroDer", p.Torso, new Vector3(0.46f, 0.62f, 0f));
            p.PiernaIzq = CreatePivot("PiernaIzq", p.Pelvis, new Vector3(-0.20f, 0f, 0f));
            p.PiernaDer = CreatePivot("PiernaDer", p.Pelvis, new Vector3(0.20f, 0f, 0f));
            p.Capa = CreatePivot("Capa", p.Torso, new Vector3(0f, 0.65f, -0.24f));
            return root;
        }

        private static Transform CreatePivot(string name, Transform parent, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go.transform;
        }

        private static GameObject CreatePart(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static void CreatePedestalTorch(Transform parent, Vector3 pos, Material flameMat)
        {
            var flame = CreatePart(PrimitiveType.Sphere, "Antorcha_Pedestal", parent, pos, new Vector3(0.28f, 0.42f, 0.28f), flameMat);
            var l = flame.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.62f, 0.22f);
            l.range = 11f;
            l.intensity = 2.8f;
            l.shadows = LightShadows.Soft;
            flame.AddComponent<TorchFlicker>();
        }

        public static void CreateAmbientParticles(Transform parent, Vector3 localPos, Color color, float radius, float rate)
        {
            var go = new GameObject("Particulas_Ambiente");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 2.6f;
            main.startSpeed = 0.45f;
            main.startSize = 0.09f;
            main.startColor = color;
            main.gravityModifier = -0.06f;
            var em = ps.emission;
            em.rateOverTime = rate;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = radius;
        }

        private static void WireAnimatorPivots(ProceduralAnimator anim, RigPivots p, bool floating, GameObject g = null, GameObject m = null, GameObject r = null)
        {
            var so = new SerializedObject(anim);
            so.FindProperty("pelvis").objectReferenceValue = p.Pelvis;
            so.FindProperty("torso").objectReferenceValue = p.Torso;
            so.FindProperty("cabeza").objectReferenceValue = p.Cabeza;
            so.FindProperty("hombroIzq").objectReferenceValue = p.HombroIzq;
            so.FindProperty("hombroDer").objectReferenceValue = p.HombroDer;
            so.FindProperty("piernaIzq").objectReferenceValue = p.PiernaIzq;
            so.FindProperty("piernaDer").objectReferenceValue = p.PiernaDer;
            so.FindProperty("capa").objectReferenceValue = p.Capa;
            so.FindProperty("esFlotante").boolValue = floating;
            if (g != null) so.FindProperty("visualGuerrero").objectReferenceValue = g;
            if (m != null) so.FindProperty("visualMago").objectReferenceValue = m;
            if (r != null) so.FindProperty("visualPicaro").objectReferenceValue = r;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static EnemyEntity AttachEnemyComponents(GameObject go, RigPivots p, bool floating, int id, int salaId, string nombre, int hp, float canvasHeight)
        {
            var anim = go.AddComponent<ProceduralAnimator>();
            WireAnimatorPivots(anim, p, floating);

            // Anillo luminoso rojo en el suelo debajo del enemigo objetivo
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "Anillo_Objetivo";
            ring.transform.SetParent(go.transform, false);
            ring.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            ring.transform.localScale = new Vector3(1.65f, 0.03f, 1.65f);
            Object.DestroyImmediate(ring.GetComponent<Collider>());
            Material redMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mat_EyeRedGlow.mat");
            if (redMat != null) ring.GetComponent<Renderer>().sharedMaterial = redMat;
            ring.SetActive(false);

            var entity = go.AddComponent<EnemyEntity>();
            entity.idEnemigo = id;
            entity.salaId = salaId;
            entity.nombreEnemigo = nombre;
            entity.puntosVidaActual = hp;
            entity.puntosVidaMax = hp;

            var wsCanvasGO = new GameObject("WorldHealthCanvas");
            wsCanvasGO.transform.SetParent(go.transform, false);
            wsCanvasGO.transform.localPosition = new Vector3(0, canvasHeight, 0);
            wsCanvasGO.transform.localScale = Vector3.one * 0.01f;
            var c = wsCanvasGO.AddComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            wsCanvasGO.GetComponent<RectTransform>().sizeDelta = new Vector2(320, 86);

            var promptGO = new GameObject("Prompt_Target");
            promptGO.transform.SetParent(wsCanvasGO.transform, false);
            var prRt = promptGO.AddComponent<RectTransform>();
            prRt.anchoredPosition = new Vector2(0, 34);
            prRt.sizeDelta = new Vector2(340, 24);
            var promptTxt = promptGO.AddComponent<Text>();
            promptTxt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            promptTxt.fontSize = 15;
            promptTxt.fontStyle = FontStyle.Bold;
            promptTxt.alignment = TextAnchor.MiddleCenter;
            promptTxt.color = new Color(1f, 0.86f, 0.28f);
            promptTxt.raycastTarget = false;
            promptTxt.text = "";
            promptGO.SetActive(false);

            var lblGO = new GameObject("Nombre");
            lblGO.transform.SetParent(wsCanvasGO.transform, false);
            var lblRt = lblGO.AddComponent<RectTransform>();
            lblRt.anchoredPosition = new Vector2(0, 10);
            lblRt.sizeDelta = new Vector2(260, 24);
            var lbl = lblGO.AddComponent<Text>();
            lbl.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            lbl.fontSize = 18;
            lbl.alignment = TextAnchor.MiddleCenter;
            lbl.color = Color.white;
            lbl.raycastTarget = false;
            lbl.text = nombre;

            var sGO = new GameObject("BarraHP");
            sGO.transform.SetParent(wsCanvasGO.transform, false);
            var sRt = sGO.AddComponent<RectTransform>();
            sRt.anchoredPosition = new Vector2(0, -14);
            sRt.sizeDelta = new Vector2(190, 16);
            var bgImg = sGO.AddComponent<Image>();
            bgImg.color = new Color(0.08f, 0.08f, 0.1f, 0.92f);
            bgImg.raycastTarget = false;
            var slider = sGO.AddComponent<Slider>();
            slider.interactable = false;
            slider.maxValue = hp;
            slider.value = hp;

            var fill = new GameObject("Fill");
            fill.transform.SetParent(sGO.transform, false);
            var fRt = fill.AddComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero; fRt.anchorMax = Vector2.one;
            fRt.offsetMin = Vector2.zero; fRt.offsetMax = Vector2.zero;
            var fillImg = fill.AddComponent<Image>();
            fillImg.color = new Color(0.86f, 0.16f, 0.16f);
            fillImg.raycastTarget = false;
            slider.fillRect = fRt;

            var so = new SerializedObject(entity);
            so.FindProperty("barraVidaWorld").objectReferenceValue = slider;
            so.FindProperty("textoNombreWorld").objectReferenceValue = lbl;
            so.FindProperty("textoPromptTarget").objectReferenceValue = promptTxt;
            so.FindProperty("anilloObjetivoSuelo").objectReferenceValue = ring;
            so.FindProperty("animatorProcedural").objectReferenceValue = anim;
            so.ApplyModifiedPropertiesWithoutUndo();

            return entity;
        }
    }
}
#endif
