#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace MazmorraDeSombras.EditorTools
{
    /// <summary>
    /// Orquestador maestro AAA en Unity Editor:
    /// - Texturas PBR 1024x1024 + Sprites UI 9-Slice nítidos.
    /// - 6 Salas con colliders sólidos (>= 0.8f), puertas físicas interactivas, brújula en el suelo y props temáticos.
    /// - Héroe con CharacterController físico real + 4 Enemigos articulados con Target Ring.
    /// - Pedestal 3D de menú + Canvas UI estricto con auto-enlazado SerializedObject.
    /// </summary>
    public static class DungeonSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/MazmorraSombras.unity";

        [MenuItem("Mazmorra/1. Construir Proyecto Completo (Texturas + Escena + UI)")]
        public static void BuildCompleteProject()
        {
            Dictionary<string, Material> mats = ProceduralTextureGenerator.GenerateAllMaterials();
            GeneratedUISprites uiSprites = ProceduralTextureGenerator.GenerateUISprites();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Atmósfera e iluminación
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.11f, 0.13f, 0.20f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.045f, 0.050f, 0.075f);
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.018f;

            var dirLightGO = new GameObject("Directional_MoonLight");
            var dirLight = dirLightGO.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.color = new Color(0.42f, 0.54f, 0.82f);
            dirLight.intensity = 0.40f;
            dirLight.shadows = LightShadows.Soft;
            dirLightGO.transform.rotation = Quaternion.Euler(48f, -32f, 0f);

            // Cámara principal
            var camGO = new GameObject("Main Camera");
            camGO.tag = "MainCamera";
            var mainCam = camGO.AddComponent<Camera>();
            mainCam.clearFlags = CameraClearFlags.SolidColor;
            mainCam.backgroundColor = RenderSettings.fogColor;
            camGO.AddComponent<AudioListener>();
            camGO.transform.position = new Vector3(0f, 8.5f, -8.5f);
            camGO.transform.LookAt(Vector3.up);

            // 6 Salas con colliders sólidos, puertas interactivas, brújula, props e inspección
            var dungeonRoot = new GameObject("Mazmorra_6_Salas").transform;
            var allDoors = new List<DoorTrigger>();
            var allInspections = new List<RoomInspectionTrigger>();
            DoorTrigger puertaTesoreria = null;

            BuildRoom(dungeonRoot, 1, "Sala1_Vestibulo_Antorcha", new Vector3(0, 0, 0), mats, allDoors, allInspections, ref puertaTesoreria,
                nDest: "Corredor de los Susurros", sDest: null, eDest: null, wDest: null, lockedN: false);

            BuildRoom(dungeonRoot, 2, "Sala2_Corredor_Susurros", new Vector3(0, 0, 16), mats, allDoors, allInspections, ref puertaTesoreria,
                nDest: null, sDest: "Vestíbulo de la Antorcha", eDest: "Armería Olvidada", wDest: "Cámara de Alquimia", lockedN: false);

            BuildRoom(dungeonRoot, 3, "Sala3_Armeria_Olvidada", new Vector3(16, 0, 16), mats, allDoors, allInspections, ref puertaTesoreria,
                nDest: null, sDest: null, eDest: null, wDest: "Corredor de los Susurros", lockedN: false);

            BuildRoom(dungeonRoot, 4, "Sala4_Camara_Alquimia", new Vector3(-16, 0, 16), mats, allDoors, allInspections, ref puertaTesoreria,
                nDest: "Antecámara Real", sDest: null, eDest: "Corredor de los Susurros", wDest: null, lockedN: false);

            BuildRoom(dungeonRoot, 5, "Sala5_Antecamara_Real", new Vector3(-16, 0, 32), mats, allDoors, allInspections, ref puertaTesoreria,
                nDest: "Tesorería Real", sDest: "Cámara de Alquimia", eDest: null, wDest: null, lockedN: true);

            BuildRoom(dungeonRoot, 6, "Sala6_Tesoreria_Real", new Vector3(-16, 0, 48), mats, allDoors, allInspections, ref puertaTesoreria,
                nDest: null, sDest: "Antecámara Real", eDest: null, wDest: null, lockedN: false);

            // Héroe articulado con CharacterController físico
            GameObject heroGO = ProceduralCharacterFactory.BuildHeroWithAllClasses(new Vector3(0f, 0.1f, 0f), mats);
            var cc = heroGO.AddComponent<CharacterController>();
            cc.skinWidth = 0.08f;
            cc.radius = 0.45f;
            cc.height = 1.8f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.stepOffset = 0.3f;
            var playerCtrl = heroGO.AddComponent<PlayerController3D>();

            // 4 Enemigos articulados con CharacterController + IA diferenciada
            var enemigosRoot = new GameObject("Enemigos_Mazmorra").transform;
            var enemigos = new EnemyEntity[]
            {
                ProceduralCharacterFactory.BuildSkeletonEnemy(enemigosRoot, 1, 2, "Esqueleto Vigilante", 45, new Vector3(0f, 0.1f, 18f), mats),
                ProceduralCharacterFactory.BuildOrcEnemy(enemigosRoot, 2, 3, "Orco Guardián", 85, new Vector3(16f, 0.1f, 17f), mats),
                ProceduralCharacterFactory.BuildWraithEnemy(enemigosRoot, 3, 4, "Espectro Sombrío", 70, new Vector3(-16f, 0.1f, 17f), mats),
                ProceduralCharacterFactory.BuildCursedKnightEnemy(enemigosRoot, 4, 5, "Caballero Maldito", 120, new Vector3(-16f, 0.1f, 34f), mats)
            };

            // Pedestal 3D de menú + MenuCamera
            MenuPedestalResult pedestal = ProceduralCharacterFactory.BuildPreviewPedestal(new Vector3(0f, 0f, -45f), mats);

            // Canvas UI nítido con 06_Ventana_Inventario y 07_Banner_Sala
            DungeonUIReferences ui = DungeonUIBuilder.BuildUI(uiSprites);

            // GameManager, NetworkLootManager, MenuPreviewController
            var gmGO = new GameObject("GameManager");
            var gameManager = gmGO.AddComponent<UnityGameManager>();
            var lootManager = gmGO.AddComponent<NetworkLootManager>();
            var menuCtrl = gmGO.AddComponent<MenuPreviewController>();

            // Configurar CharacterController + IA diferenciada en cada enemigo
            ConfigureEnemyAI(enemigos[0], new Vector3(0, 0, 16), 9, 3.2f, 2.4f, 2.2f, false, gameManager, heroGO.transform);
            ConfigureEnemyAI(enemigos[1], new Vector3(16, 0, 16), 14, 2.8f, 2.5f, 2.4f, false, gameManager, heroGO.transform);
            ConfigureEnemyAI(enemigos[2], new Vector3(-16, 0, 16), 15, 4.5f, 4.0f, 2.2f, true, gameManager, heroGO.transform);
            ConfigureEnemyAI(enemigos[3], new Vector3(-16, 0, 32), 18, 2.6f, 2.7f, 2.8f, false, gameManager, heroGO.transform);

            // Enlazar GameManager a puertas y puntos de inspección
            foreach (var door in allDoors)
            {
                var dso = new SerializedObject(door);
                dso.FindProperty("gameManager").objectReferenceValue = gameManager;
                dso.ApplyModifiedPropertiesWithoutUndo();
            }
            foreach (var insp in allInspections)
            {
                var iso = new SerializedObject(insp);
                iso.FindProperty("gameManager").objectReferenceValue = gameManager;
                iso.ApplyModifiedPropertiesWithoutUndo();
            }

            WirePlayerController(playerCtrl, camGO.transform, gameManager, heroGO.GetComponent<ProceduralAnimator>());
            WireLootManager(lootManager, gameManager, playerCtrl, ui);
            WireMenuPreviewController(menuCtrl, pedestal, mainCam, ui);
            WireGameManager(gameManager, playerCtrl, lootManager, menuCtrl, enemigos, puertaTesoreria, ui);

            if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
                AssetDatabase.CreateFolder("Assets", "Scenes");

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();

            Debug.Log($"[DungeonSceneBuilder] Proyecto construido con colisiones sólidas, puertas interactivas y props en {ScenePath}. ¡Pulsa Play!");
        }

        private static void ConfigureEnemyAI(
            EnemyEntity enemy, Vector3 roomCenter, int dano, float vel, float rangoAtk, float cdAtk, bool rangoMagico,
            UnityGameManager gm, Transform jugador)
        {
            var cc = enemy.gameObject.AddComponent<CharacterController>();
            cc.skinWidth = 0.08f;
            cc.radius = 0.45f;
            cc.height = 1.8f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.stepOffset = 0.3f;

            enemy.danoAtaque = dano;
            enemy.velocidadMovimiento = vel;
            enemy.rangoAtaque = rangoAtk;
            enemy.cooldownAtaque = cdAtk;
            enemy.ataqueADistanciaMagico = rangoMagico;
            enemy.centroSala = roomCenter;

            var so = new SerializedObject(enemy);
            so.FindProperty("gameManager").objectReferenceValue = gm;
            so.FindProperty("jugadorTransform").objectReferenceValue = jugador;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildRoom(
            Transform parent, int roomId, string roomName, Vector3 center, Dictionary<string, Material> mats,
            List<DoorTrigger> allDoors, List<RoomInspectionTrigger> allInspections, ref DoorTrigger puertaTesoreria,
            string nDest, string sDest, string eDest, string wDest, bool lockedN)
        {
            var room = new GameObject(roomName).transform;
            room.SetParent(parent);
            room.position = center;

            Material floorMat = roomId == 6 ? mats["Mat_TreasuryFloor"] : mats["Mat_StoneFloor"];
            Material wallMat = mats["Mat_DungeonWall"];

            // Suelo sólido con BoxCollider
            CreateSolidBox("Suelo", room, new Vector3(0, -0.5f, 0), new Vector3(16f, 1f, 16f), floorMat);

            // Muros sólidos de grosor >= 0.9f con arcos de puerta, triggers y brújula en el suelo
            BuildWallSide(room, "Muro_Norte", "NORTE", "N", new Vector3(0, 2.5f, 7.55f), Quaternion.identity, wallMat, nDest, lockedN ? mats["Mat_DoorLocked"] : null, allDoors, ref puertaTesoreria);
            BuildWallSide(room, "Muro_Sur", "SUR", "S", new Vector3(0, 2.5f, -7.55f), Quaternion.Euler(0, 180, 0), wallMat, sDest, null, allDoors, ref puertaTesoreria);
            BuildWallSide(room, "Muro_Este", "ESTE", "E", new Vector3(7.55f, 2.5f, 0), Quaternion.Euler(0, 90, 0), wallMat, eDest, null, allDoors, ref puertaTesoreria);
            BuildWallSide(room, "Muro_Oeste", "OESTE", "O", new Vector3(-7.55f, 2.5f, 0), Quaternion.Euler(0, -90, 0), wallMat, wDest, null, allDoors, ref puertaTesoreria);

            // 4 Columnas en esquinas con BoxCollider sólido
            Vector3[] corners =
            {
                new Vector3(-6.4f, 2.5f, -6.4f), new Vector3(6.4f, 2.5f, -6.4f),
                new Vector3(-6.4f, 2.5f, 6.4f),  new Vector3(6.4f, 2.5f, 6.4f)
            };
            for (int i = 0; i < corners.Length; i++)
            {
                var col = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                col.name = $"Columna_{i + 1}";
                col.transform.SetParent(room, false);
                col.transform.localPosition = corners[i];
                col.transform.localScale = new Vector3(1.1f, 2.5f, 1.1f);
                col.GetComponent<Renderer>().sharedMaterial = wallMat;
                Object.DestroyImmediate(col.GetComponent<Collider>());
                var bc = col.AddComponent<BoxCollider>();
                bc.isTrigger = false;
            }

            CreateTorch(room, new Vector3(-6.0f, 3.2f, 0f), mats["Mat_TorchFlame"]);
            CreateTorch(room, new Vector3(6.0f, 3.2f, 0f), mats["Mat_TorchFlame"]);

            // Polvo/ceniza ambiental
            ProceduralCharacterFactory.CreateAmbientParticles(
                room, new Vector3(0f, 2.4f, 0f),
                roomId == 6 ? new Color(1f, 0.85f, 0.35f, 0.55f) : new Color(0.75f, 0.78f, 0.88f, 0.35f),
                5.5f, 8f);

            // Props temáticos específicos por sala + puntos de inspección
            BuildRoomProps(room, roomId, mats, allInspections);
        }

        private static void CreateInspectionPoint(Transform room, string nombre, string narrativa, Vector3 localPos, List<RoomInspectionTrigger> list)
        {
            var go = new GameObject($"Inspeccion_{nombre.Replace(" ", "_")}");
            go.transform.SetParent(room, false);
            go.transform.localPosition = localPos;
            var bc = go.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = new Vector3(2.8f, 2.4f, 2.8f);
            var trig = go.AddComponent<RoomInspectionTrigger>();
            trig.nombreObjeto = nombre;
            trig.textoNarrativo = narrativa;
            list.Add(trig);
        }

        private static void BuildRoomProps(Transform room, int roomId, Dictionary<string, Material> mats, List<RoomInspectionTrigger> allInspections)
        {
            switch (roomId)
            {
                case 1: // Vestíbulo de la Antorcha (Zona Segura)
                    CreateDecorPart(PrimitiveType.Cube, "Alfombra_Roja", room, new Vector3(0, 0.02f, 1.5f), new Vector3(3.2f, 0.04f, 10f), mats["Mat_CrimsonCape"]);
                    CreateSolidBox("Brasero_Base", room, new Vector3(-3.6f, 0.45f, 2.8f), new Vector3(1.1f, 0.9f, 1.1f), mats["Mat_RustyIron"]);
                    CreateDecorPart(PrimitiveType.Sphere, "Brasero_Fuego", room, new Vector3(-3.6f, 1.05f, 2.8f), new Vector3(0.7f, 0.45f, 0.7f), mats["Mat_TorchFlame"]);
                    ProceduralCharacterFactory.CreateAmbientParticles(room, new Vector3(-3.6f, 1.2f, 2.8f), new Color(0.35f, 0.95f, 0.45f, 0.75f), 0.7f, 14f);
                    CreateInspectionPoint(room, "Brasero Curativo", "Las llamas esmeralda y doradas pulsan con magia restauradora (+5 HP y +5 MP cada 30 segundos gracias al Event Scheduler de MySQL).", new Vector3(-3.6f, 1.0f, 2.8f), allInspections);
                    break;

                case 2: // Corredor de los Susurros
                    for (int i = -2; i <= 2; i++)
                        CreateSolidBox($"Reja_N_{i}", room, new Vector3(i * 1.1f, 1.6f, 6.2f), new Vector3(0.14f, 3.2f, 0.14f), mats["Mat_RustyIron"]);
                    CreateSolidBox("Caja_Madera_1", room, new Vector3(-5.2f, 0.55f, -4.5f), new Vector3(1.1f, 1.1f, 1.1f), mats["Mat_DoorWood"]);
                    CreateSolidBox("Caja_Madera_2", room, new Vector3(-4.0f, 0.45f, -4.8f), new Vector3(0.9f, 0.9f, 0.9f), mats["Mat_DoorWood"]);
                    CreateSolidBox("Caja_Madera_Top", room, new Vector3(-5.0f, 1.45f, -4.6f), new Vector3(0.8f, 0.8f, 0.8f), mats["Mat_DoorWood"]);
                    ProceduralCharacterFactory.CreateAmbientParticles(room, new Vector3(0f, 0.5f, 0f), new Color(0.65f, 0.70f, 0.80f, 0.28f), 4.5f, 12f);
                    CreateInspectionPoint(room, "Cajas de Provisiones", "Viejas cajas selladas con el escudo del reino. Entre el polvo se escuchan ecos metálicos que provienen de la Armería al Este.", new Vector3(-4.6f, 1.0f, -4.5f), allInspections);
                    break;

                case 3: // Armería Olvidada
                    CreateSolidBox("Yunque_Base", room, new Vector3(4.2f, 0.55f, -3.5f), new Vector3(1.4f, 1.1f, 0.9f), mats["Mat_SteelBrushed"]);
                    CreateSolidBox("Bastidor_Armas", room, new Vector3(4.8f, 1.2f, 4.2f), new Vector3(0.6f, 2.4f, 2.8f), mats["Mat_DoorWood"]);
                    CreateSolidBox("Barril_1", room, new Vector3(-3.8f, 0.6f, 4.8f), new Vector3(1.0f, 1.2f, 1.0f), mats["Mat_DoorWood"]);
                    CreateSolidBox("Barril_2", room, new Vector3(-2.5f, 0.6f, 5.2f), new Vector3(1.0f, 1.2f, 1.0f), mats["Mat_DoorWood"]);
                    CreateDecorPart(PrimitiveType.Cube, "Escudo_Colgado", room, new Vector3(6.9f, 2.6f, 0f), new Vector3(0.15f, 1.4f, 1.1f), mats["Mat_GoldTrim"]);
                    CreateInspectionPoint(room, "Yunque del Herrero", "Un yunque cubierto de muescas de batalla. Aquí se forjaron las hojas de acero sombrío que portaban los antiguos guardianes.", new Vector3(4.2f, 1.0f, -3.5f), allInspections);
                    break;

                case 4: // Cámara de Alquimia
                    CreateSolidBox("Mesa_Alquimia_1", room, new Vector3(-4.8f, 0.55f, -3.2f), new Vector3(1.4f, 1.1f, 3.2f), mats["Mat_DungeonWall"]);
                    CreateDecorPart(PrimitiveType.Cylinder, "Pocion_Verde", room, new Vector3(-4.8f, 1.32f, -2.5f), new Vector3(0.28f, 0.25f, 0.28f), mats["Mat_RogueEmerald"]);
                    CreateDecorPart(PrimitiveType.Cylinder, "Pocion_Azul", room, new Vector3(-4.6f, 1.32f, -3.2f), new Vector3(0.28f, 0.28f, 0.28f), mats["Mat_MageCrystal"]);
                    CreateDecorPart(PrimitiveType.Cylinder, "Pocion_Roja", room, new Vector3(-4.9f, 1.32f, -3.9f), new Vector3(0.26f, 0.24f, 0.26f), mats["Mat_EyeRedGlow"]);
                    CreateSolidBox("Estanteria_Alquimia", room, new Vector3(4.5f, 1.6f, -5.8f), new Vector3(3.2f, 3.2f, 0.8f), mats["Mat_DoorWood"]);
                    CreateInspectionPoint(room, "Mesa de Pociones", "Frascos de alquimia aún burbujeantes. Una nota arrugada advierte: 'Solo quien derrote al Caballero Maldito obtendrá la Llave Real de Oro'.", new Vector3(-4.4f, 1.0f, -3.2f), allInspections);
                    break;

                case 5: // Antecámara Real
                    CreateDecorPart(PrimitiveType.Cube, "Alfombra_Purpura", room, new Vector3(0, 0.02f, 0f), new Vector3(3.4f, 0.04f, 13.5f), mats["Mat_KnightPurpleCape"]);
                    CreateSolidBox("Estatua_Izq", room, new Vector3(-3.8f, 1.6f, 3.2f), new Vector3(1.3f, 3.2f, 1.3f), mats["Mat_KnightBlackArmor"]);
                    CreateSolidBox("Estatua_Der", room, new Vector3(3.8f, 1.6f, 3.2f), new Vector3(1.3f, 3.2f, 1.3f), mats["Mat_KnightBlackArmor"]);
                    CreateInspectionPoint(room, "Runas de la Puerta Sellada", "La inscripción dorada reza: 'Solo un héroe de Nivel 3 o superior con la Llave Real de Oro podrá cruzar hacia la Tesorería Real'.", new Vector3(0f, 1.0f, 5.4f), allInspections);
                    break;

                case 6: // Tesorería Real
                    CreateSolidBox("Pedestal_Tesoro", room, new Vector3(0f, 0.35f, 2.2f), new Vector3(3.4f, 0.7f, 2.6f), mats["Mat_PedestalStone"]);
                    CreateSolidBox("Cofre_Tesoro_Real", room, new Vector3(0f, 1.35f, 2.2f), new Vector3(2.2f, 1.3f, 1.3f), mats["Mat_TreasuryGold"]);
                    CreateSolidBox("Monton_Oro_Izq", room, new Vector3(-4.2f, 0.45f, 3.5f), new Vector3(1.8f, 0.9f, 1.6f), mats["Mat_TreasuryGold"]);
                    CreateSolidBox("Monton_Oro_Der", room, new Vector3(4.2f, 0.45f, 3.5f), new Vector3(1.8f, 0.9f, 1.6f), mats["Mat_TreasuryGold"]);
                    CreateInspectionPoint(room, "Cofre del Tesoro Real", "¡Has conquistado La Mazmorra de Sombras! El cofre rebosa de oro antiguo y reliquias dignas de una leyenda.", new Vector3(0f, 1.0f, 0.6f), allInspections);

                    var spotGO = new GameObject("SpotLight_Tesoreria");
                    spotGO.transform.SetParent(room, false);
                    spotGO.transform.localPosition = new Vector3(0f, 7.5f, 2.2f);
                    spotGO.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    var spot = spotGO.AddComponent<Light>();
                    spot.type = LightType.Spot;
                    spot.color = new Color(1f, 0.88f, 0.45f);
                    spot.intensity = 6.5f;
                    spot.range = 16f;
                    spot.spotAngle = 48f;
                    break;
            }
        }

        private static void BuildWallSide(
            Transform room, string name, string dirName, string compassLetter, Vector3 localPos, Quaternion rot,
            Material wallMat, string destRoomName, Material lockedDoorMat,
            List<DoorTrigger> allDoors, ref DoorTrigger puertaTesoreria)
        {
            var holder = new GameObject(name).transform;
            holder.SetParent(room, false);
            holder.localPosition = localPos;
            holder.localRotation = rot;

            bool hasDoorway = !string.IsNullOrEmpty(destRoomName);

            if (!hasDoorway)
            {
                // Muro sólido completo (grosor 0.9f)
                CreateSolidBox("Bloque_Muro", holder, Vector3.zero, new Vector3(16f, 5f, 0.9f), wallMat);
            }
            else
            {
                // Segmentos izquierdo, derecho y dintel con BoxCollider sólido (grosor 0.9f)
                CreateSolidBox("Muro_Izq", holder, new Vector3(-5.0f, 0, 0), new Vector3(6.0f, 5f, 0.9f), wallMat);
                CreateSolidBox("Muro_Der", holder, new Vector3(5.0f, 0, 0), new Vector3(6.0f, 5f, 0.9f), wallMat);
                CreateSolidBox("Dintel_Superior", holder, new Vector3(0, 1.85f, 0), new Vector3(4.2f, 1.3f, 0.95f), wallMat);

                // Trigger interactivo de la puerta
                var trigGO = new GameObject($"Puerta_Trigger_{dirName}");
                trigGO.transform.SetParent(holder, false);
                trigGO.transform.localPosition = new Vector3(0, -1.2f, -0.8f);
                var trigBox = trigGO.AddComponent<BoxCollider>();
                trigBox.isTrigger = true;
                trigBox.size = new Vector3(3.6f, 2.8f, 2.6f);

                var doorComp = trigGO.AddComponent<DoorTrigger>();
                doorComp.direccion = dirName;
                doorComp.salaDestinoNombre = destRoomName;
                doorComp.esPuertaBloqueada = lockedDoorMat != null;

                if (lockedDoorMat != null)
                {
                    var doorLeaf = CreateSolidBox("Puerta_Bloqueada_Tesoreria", holder, new Vector3(0, -0.65f, 0), new Vector3(4.0f, 3.7f, 0.8f), lockedDoorMat);
                    doorComp.colliderSolido = doorLeaf.GetComponent<BoxCollider>();
                    doorComp.hojaPuerta = doorLeaf.transform;
                    puertaTesoreria = doorComp;
                }

                allDoors.Add(doorComp);

                // Indicador de brújula (N, S, E, O) en el suelo frente a la puerta
                CreateCompassMarker(holder, compassLetter, new Vector3(0, -2.46f, -1.8f));
            }
        }

        private static void CreateCompassMarker(Transform wallHolder, string letter, Vector3 localPos)
        {
            var go = new GameObject($"Brujula_{letter}");
            go.transform.SetParent(wallHolder, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            go.transform.localScale = Vector3.one * 0.02f;

            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(80, 80);

            var txt = go.AddComponent<Text>();
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.text = letter;
            txt.fontSize = 52;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = new Color(0.95f, 0.78f, 0.28f, 0.85f);
            txt.raycastTarget = false;
        }

        private static GameObject CreateSolidBox(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            var bc = go.GetComponent<BoxCollider>();
            if (bc == null) bc = go.AddComponent<BoxCollider>();
            bc.isTrigger = false;
            return go;
        }

        private static GameObject CreateDecorPart(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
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

        private static void CreateTorch(Transform room, Vector3 localPos, Material flameMat)
        {
            var flame = CreateDecorPart(PrimitiveType.Sphere, "Antorcha", room, localPos, new Vector3(0.30f, 0.44f, 0.30f), flameMat);
            var light = flame.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1.0f, 0.60f, 0.20f);
            light.range = 15f;
            light.intensity = 2.8f;
            light.shadows = LightShadows.Soft;
            flame.AddComponent<TorchFlicker>();
        }

        private static void WirePlayerController(PlayerController3D ctrl, Transform cam, UnityGameManager gm, ProceduralAnimator anim)
        {
            var so = new SerializedObject(ctrl);
            so.FindProperty("camaraPrincipal").objectReferenceValue = cam;
            so.FindProperty("gameManager").objectReferenceValue = gm;
            so.FindProperty("animatorProcedural").objectReferenceValue = anim;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void WireLootManager(NetworkLootManager lm, UnityGameManager gm, PlayerController3D ctrl, DungeonUIReferences ui)
        {
            var so = new SerializedObject(lm);
            so.FindProperty("gameManager").objectReferenceValue = gm;
            so.FindProperty("playerController").objectReferenceValue = ctrl;
            so.FindProperty("txtContenidoLateral").objectReferenceValue = ui.TxtContenidoLateral;
            so.FindProperty("btnAbrirInventarioHUD").objectReferenceValue = ui.BtnTabInventario;
            so.FindProperty("btnTabRanking").objectReferenceValue = ui.BtnTabRanking;
            so.FindProperty("ventanaInventarioModal").objectReferenceValue = ui.VentanaInventarioModal;
            so.FindProperty("btnFondoCerrarInventario").objectReferenceValue = ui.BtnFondoCerrarInventario;
            so.FindProperty("btnCerrarInventarioX").objectReferenceValue = ui.BtnCerrarInventarioX;
            so.FindProperty("txtOroInventario").objectReferenceValue = ui.TxtOroInventario;
            so.FindProperty("contenedorFilasInventario").objectReferenceValue = ui.ContenedorFilasInventario;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void WireMenuPreviewController(MenuPreviewController mc, MenuPedestalResult ped, Camera mainCam, DungeonUIReferences ui)
        {
            var so = new SerializedObject(mc);
            so.FindProperty("menuCamera").objectReferenceValue = ped.MenuCamera;
            so.FindProperty("mainCamera").objectReferenceValue = mainCam;
            so.FindProperty("pedestalHeroPivot").objectReferenceValue = ped.HeroPivot;
            so.FindProperty("previewGuerrero").objectReferenceValue = ped.PreviewGuerrero;
            so.FindProperty("previewMago").objectReferenceValue = ped.PreviewMago;
            so.FindProperty("previewPicaro").objectReferenceValue = ped.PreviewPicaro;
            so.FindProperty("classSwitchParticles").objectReferenceValue = ped.SwitchParticles;

            so.FindProperty("modalLoginGroup").objectReferenceValue = ui.ModalLoginGroup;
            so.FindProperty("hudContainerGroup").objectReferenceValue = ui.HudContainerGroup;

            so.FindProperty("btnClaseGuerrero").objectReferenceValue = ui.BtnClaseGuerrero;
            so.FindProperty("btnClaseMago").objectReferenceValue = ui.BtnClaseMago;
            so.FindProperty("btnClasePicaro").objectReferenceValue = ui.BtnClasePicaro;
            so.FindProperty("outlineGuerrero").objectReferenceValue = ui.OutlineGuerrero;
            so.FindProperty("outlineMago").objectReferenceValue = ui.OutlineMago;
            so.FindProperty("outlinePicaro").objectReferenceValue = ui.OutlinePicaro;

            so.FindProperty("statHP").objectReferenceValue = ui.StatHP;
            so.FindProperty("statMP").objectReferenceValue = ui.StatMP;
            so.FindProperty("statFuerza").objectReferenceValue = ui.StatFuerza;
            so.FindProperty("statInteligencia").objectReferenceValue = ui.StatInteligencia;
            so.FindProperty("statAgilidad").objectReferenceValue = ui.StatAgilidad;
            so.FindProperty("txtDescripcionClase").objectReferenceValue = ui.TxtDescripcionClase;

            so.FindProperty("inputNickname").objectReferenceValue = ui.InputNickname;
            so.FindProperty("nicknameOutline").objectReferenceValue = ui.NicknameOutline;
            so.FindProperty("focusOutlineClases").objectReferenceValue = ui.FocusOutlineClases;
            so.FindProperty("focusOutlineEntrar").objectReferenceValue = ui.FocusOutlineEntrar;
            so.FindProperty("btnEntrarMazmorra").objectReferenceValue = ui.BtnEntrarMazmorra;
            so.FindProperty("txtEstadoLogin").objectReferenceValue = ui.TxtEstadoLogin;
            so.FindProperty("txtPlacaClaseDerecha").objectReferenceValue = ui.TxtPlacaClaseDerecha;
            so.FindProperty("iconoEstadoMySQL").objectReferenceValue = ui.IconoEstadoMySQL;
            so.FindProperty("txtEstadoMySQL").objectReferenceValue = ui.TxtEstadoMySQL;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void WireGameManager(UnityGameManager gm, PlayerController3D ctrl, NetworkLootManager lm, MenuPreviewController mc, EnemyEntity[] enemigos, DoorTrigger puertaTesoreria, DungeonUIReferences ui)
        {
            var so = new SerializedObject(gm);
            so.FindProperty("playerController").objectReferenceValue = ctrl;
            so.FindProperty("lootManager").objectReferenceValue = lm;
            so.FindProperty("menuPreviewController").objectReferenceValue = mc;
            so.FindProperty("puertaTesoreria").objectReferenceValue = puertaTesoreria;

            var arrProp = so.FindProperty("enemigosEnEscena");
            arrProp.arraySize = enemigos.Length;
            for (int i = 0; i < enemigos.Length; i++)
                arrProp.GetArrayElementAtIndex(i).objectReferenceValue = enemigos[i];

            so.FindProperty("txtCabeceraHeroe").objectReferenceValue = ui.TxtCabeceraHeroe;
            so.FindProperty("sliderHP").objectReferenceValue = ui.SliderHP;
            so.FindProperty("txtHP").objectReferenceValue = ui.TxtHP;
            so.FindProperty("sliderMP").objectReferenceValue = ui.SliderMP;
            so.FindProperty("txtMP").objectReferenceValue = ui.TxtMP;
            so.FindProperty("sliderXP").objectReferenceValue = ui.SliderXP;
            so.FindProperty("txtRecursos").objectReferenceValue = ui.TxtRecursos;

            so.FindProperty("txtConsolaNarrativa").objectReferenceValue = ui.TxtConsolaNarrativa;
            so.FindProperty("scrollConsola").objectReferenceValue = ui.ScrollConsola;

            so.FindProperty("btnNorte").objectReferenceValue = ui.BtnNorte;
            so.FindProperty("btnSur").objectReferenceValue = ui.BtnSur;
            so.FindProperty("btnEste").objectReferenceValue = ui.BtnEste;
            so.FindProperty("btnOeste").objectReferenceValue = ui.BtnOeste;
            so.FindProperty("btnMirar").objectReferenceValue = ui.BtnMirar;
            so.FindProperty("btnAtacar").objectReferenceValue = ui.BtnAtacar;
            so.FindProperty("btnGuardarNube").objectReferenceValue = ui.BtnGuardarNube;

            so.FindProperty("panelModalLogin").objectReferenceValue = ui.PanelModalLogin;
            so.FindProperty("inputNickname").objectReferenceValue = ui.InputNickname;
            so.FindProperty("btnEntrarMazmorra").objectReferenceValue = ui.BtnEntrarMazmorra;
            so.FindProperty("txtEstadoLogin").objectReferenceValue = ui.TxtEstadoLogin;
            so.FindProperty("bannerInteraccion").objectReferenceValue = ui.BannerInteraccion;
            so.FindProperty("txtBannerInteraccion").objectReferenceValue = ui.TxtBannerInteraccion;
            so.FindProperty("bannerSalaGroup").objectReferenceValue = ui.BannerSalaGroup;
            so.FindProperty("txtBannerSalaTitulo").objectReferenceValue = ui.TxtBannerSalaTitulo;
            so.FindProperty("txtBannerSalaSubtitulo").objectReferenceValue = ui.TxtBannerSalaSubtitulo;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
#endif
