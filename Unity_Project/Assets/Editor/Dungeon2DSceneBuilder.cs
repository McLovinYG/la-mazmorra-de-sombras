#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MazmorraDeSombras.EditorTools
{
    /// <summary>
    /// Constructor maestro 2D estilo 16-Bit Retro Maniac / Classic Dungeon RPG:
    /// Menú: Mazmorra 2D > 1. Construir Escena 2D Completa
    /// Construye las 8 salas con muros 2.5D, sombras proyectadas, pilares, tapices, librerías,
    /// antorchas/braseros animados, UI 16-bit azul-oro con scanlines CRT y minimapa con conectores.
    /// </summary>
    public static class Dungeon2DSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/MazmorraSombras2D.unity";

        [MenuItem("Mazmorra 2D/1. Construir Escena 2D Completa")]
        public static void BuildComplete2DScene()
        {
            Dictionary<string, Sprite> spr = ProceduralSpriteGenerator2D.GenerateAllSprites();
            GeneratedUISprites uiSpr = ProceduralTextureGenerator.GenerateUISprites();
            // Sobrescribir con marcos 16-bit retro pixel-perfect
            uiSpr.PanelDark = spr["UI_RetroWindow"];
            uiSpr.ButtonNormal = spr["UI_RetroButton"];
            uiSpr.ButtonHover = spr["UI_RetroButtonHover"];
            uiSpr.ButtonPressed = spr["UI_RetroButton"];

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Cámara 2D Ortográfica con CameraFollow2D (SmoothDamp + Look-Ahead + Screen Shake)
            var camGO = new GameObject("Main Camera");
            camGO.tag = "MainCamera";
            var cam = camGO.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 7.4f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.035f, 0.04f, 0.075f);
            camGO.AddComponent<AudioListener>();
            camGO.transform.position = new Vector3(0f, 0f, -10f);
            var camFollow = camGO.AddComponent<CameraFollow2D>();

            // 8 Salas conectadas con arquitectura 2.5D retro y barreras sólidas en puertas
            var worldRoot = new GameObject("Mazmorra2D_Retro_8_Salas").transform;
            var doors = new List<RoomDoor2D>();
            var chests = new List<ChestInteractable2D>();
            RoomDoor2D puertaTesoreria = null;
            MerchantNPC2D mercader = null;

            BuildRoom2D(worldRoot, 1, "Sala1_Vestibulo", new Vector2(0, 0), spr, doors, chests, ref puertaTesoreria, ref mercader, "Corredor de los Susurros", null, null, null, false);
            BuildRoom2D(worldRoot, 2, "Sala2_Corredor", new Vector2(0, 16), spr, doors, chests, ref puertaTesoreria, ref mercader, null, "Vestíbulo de la Antorcha", "Armería Olvidada", "Cámara de Alquimia", false);
            BuildRoom2D(worldRoot, 3, "Sala3_Armeria", new Vector2(16, 16), spr, doors, chests, ref puertaTesoreria, ref mercader, null, null, "Catacumbas del Este", "Corredor de los Susurros", false);
            BuildRoom2D(worldRoot, 4, "Sala4_Alquimia", new Vector2(-16, 16), spr, doors, chests, ref puertaTesoreria, ref mercader, "Antecámara Real", null, "Corredor de los Susurros", "Santuario Oculto", false);
            BuildRoom2D(worldRoot, 5, "Sala5_Antecamara", new Vector2(-16, 32), spr, doors, chests, ref puertaTesoreria, ref mercader, "Tesorería Real", "Cámara de Alquimia", null, null, true);
            BuildRoom2D(worldRoot, 6, "Sala6_Tesoreria", new Vector2(-16, 48), spr, doors, chests, ref puertaTesoreria, ref mercader, null, "Antecámara Real", null, null, false);
            BuildRoom2D(worldRoot, 7, "Sala7_Catacumbas", new Vector2(32, 16), spr, doors, chests, ref puertaTesoreria, ref mercader, null, null, null, "Armería Olvidada", false);
            BuildRoom2D(worldRoot, 8, "Sala8_Santuario", new Vector2(-32, 16), spr, doors, chests, ref puertaTesoreria, ref mercader, null, null, "Cámara de Alquimia", null, false);

            // Jugador 2D con animación multiframe y TrailRenderer de Dash
            var playerGO = new GameObject("Heroe_2D");
            playerGO.transform.position = Vector3.zero;
            var pSr = playerGO.AddComponent<SpriteRenderer>();
            pSr.sprite = spr["Hero_Guerrero_Idle_0"];
            pSr.sortingOrder = 10;
            playerGO.AddComponent<CircleCollider2D>().radius = 0.38f;
            playerGO.AddComponent<Rigidbody2D>();
            var trail = playerGO.AddComponent<TrailRenderer>();
            trail.time = 0.22f;
            trail.startWidth = 0.55f;
            trail.endWidth = 0.05f;
            trail.sortingOrder = 8;
            trail.emitting = false;
            trail.startColor = new Color(0.55f, 0.85f, 1f, 0.65f);
            trail.endColor = new Color(0.25f, 0.55f, 1f, 0f);
            trail.material = new Material(Shader.Find("Sprites/Default"));

            var heroAnim = playerGO.AddComponent<EnemyAnimator2D>();
            var heroDmg = playerGO.AddComponent<DamageFeedback2D>();
            WireMultiframeAnimator(heroAnim, spr, "Hero_Guerrero", null, false);
            var playerCtrl = playerGO.AddComponent<PlayerController2D>();

            // 7 Enemigos 2D con animación multiframe + telegrafiado (!)
            var enemiesRoot = new GameObject("Enemigos_2D").transform;
            var enemies = new EnemyAI2D[]
            {
                BuildEnemy2D(enemiesRoot, 1, 2, "Esqueleto Vigilante", 45, 9, 2.8f, 1.75f, 2.0f, new Vector2(-2f, 17.5f), new Vector2(0, 16), "Enemy_Skeleton", spr, false),
                BuildEnemy2D(enemiesRoot, 5, 2, "Esqueleto Centinela", 40, 8, 2.9f, 1.75f, 2.1f, new Vector2(2.5f, 17.5f), new Vector2(0, 16), "Enemy_Skeleton", spr, false),
                BuildEnemy2D(enemiesRoot, 2, 3, "Orco Guardián", 85, 14, 2.5f, 1.9f, 2.3f, new Vector2(16f, 17f), new Vector2(16, 16), "Enemy_Orc", spr, false),
                BuildEnemy2D(enemiesRoot, 3, 4, "Espectro Sombrío", 70, 15, 3.6f, 3.0f, 2.0f, new Vector2(-16f, 17f), new Vector2(-16, 16), "Enemy_Wraith", spr, true),
                BuildEnemy2D(enemiesRoot, 4, 5, "Caballero Maldito", 120, 18, 2.4f, 2.0f, 2.6f, new Vector2(-16f, 34f), new Vector2(-16, 32), "Enemy_Knight", spr, false),
                BuildEnemy2D(enemiesRoot, 6, 7, "Esqueleto de Catacumba", 60, 11, 3.0f, 1.75f, 2.0f, new Vector2(30f, 17.5f), new Vector2(32, 16), "Enemy_Skeleton", spr, false),
                BuildEnemy2D(enemiesRoot, 7, 7, "Bruto de las Sombras", 90, 14, 2.6f, 1.9f, 2.3f, new Vector2(34f, 15.5f), new Vector2(32, 16), "Enemy_Orc", spr, false)
            };

            // GameManager2D + Canvas UI Retro 16-Bit
            var gmGO = new GameObject("GameManager2D");
            var gm = gmGO.AddComponent<GameManager2D>();

            BuildAndWireUI2D(gm, playerCtrl, camFollow, spr, uiSpr, enemies, puertaTesoreria, doors, chests, mercader);

            if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
            Debug.Log($"[Dungeon2DSceneBuilder] Rediseño 16-Bit Retro guardado en {ScenePath}. ¡Pulsa Play!");
        }

        private static void BuildRoom2D(
            Transform parent, int roomId, string name, Vector2 center, Dictionary<string, Sprite> spr,
            List<RoomDoor2D> doors, List<ChestInteractable2D> chests, ref RoomDoor2D puertaTesoreria, ref MerchantNPC2D mercader,
            string nDest, string sDest, string eDest, string wDest, bool lockedN)
        {
            var room = new GameObject(name).transform;
            room.SetParent(parent);
            room.position = center;

            // Techo superior extra (y = 7) para fachada 2.5D retro
            for (int x = -6; x <= 6; x++)
                CreateDecor2D(room, $"Cap_{x}", new Vector2(x, 7), spr["Tile_WallTop"], 3, false);

            // Suelo 13x13 con variaciones + muros sólidos + sombra proyectada del muro norte
            for (int y = -6; y <= 6; y++)
            {
                for (int x = -6; x <= 6; x++)
                {
                    bool isWall = x == -6 || x == 6 || y == -6 || y == 6;
                    bool doorGap =
                        (y == 6 && Mathf.Abs(x) <= 1 && nDest != null) ||
                        (y == -6 && Mathf.Abs(x) <= 1 && sDest != null) ||
                        (x == 6 && Mathf.Abs(y) <= 1 && eDest != null) ||
                        (x == -6 && Mathf.Abs(y) <= 1 && wDest != null);

                    var tile = new GameObject($"T_{x}_{y}");
                    tile.transform.SetParent(room, false);
                    tile.transform.localPosition = new Vector3(x, y, 0);
                    var sr = tile.AddComponent<SpriteRenderer>();

                    if (isWall && !doorGap)
                    {
                        sr.sprite = (y == 6) ? spr["Tile_Wall"] : spr["Tile_WallTop"];
                        sr.sortingOrder = 2;
                        tile.AddComponent<BoxCollider2D>().isTrigger = false;
                    }
                    else
                    {
                        if (roomId == 6) sr.sprite = spr["Tile_TreasuryFloor"];
                        else
                        {
                            int hash = Mathf.Abs(x * 17 + y * 31 + roomId * 7) % 10;
                            sr.sprite = hash == 0 ? spr["Tile_StoneFloor_Crack"] : (hash < 3 ? spr["Tile_StoneFloor_B"] : spr["Tile_StoneFloor"]);
                        }
                        sr.sortingOrder = 0;

                        // Sombra proyectada en el suelo justo debajo del muro norte
                        if (y == 5 && !doorGap)
                            CreateDecor2D(room, $"Sh_{x}", new Vector2(x, y), spr["Tile_ShadowStrip"], 1, false);
                    }
                }
            }

            // Puertas interactivas
            if (nDest != null) AddDoor2D(room, "NORTE", nDest, new Vector2(0, 6), spr, lockedN, doors, ref puertaTesoreria);
            if (sDest != null) AddDoor2D(room, "SUR", sDest, new Vector2(0, -6), spr, false, doors, ref puertaTesoreria);
            if (eDest != null) AddDoor2D(room, "ESTE", eDest, new Vector2(6, 0), spr, false, doors, ref puertaTesoreria);
            if (wDest != null) AddDoor2D(room, "OESTE", wDest, new Vector2(-6, 0), spr, false, doors, ref puertaTesoreria);

            // Antorchas animadas en pared norte
            CreateAnimatedProp(room, "Antorcha_I", new Vector2(-4f, 5.8f), spr["Prop_Torch"], 5, false, RetroAnimator2D.TipoAnimacion.Antorcha);
            CreateAnimatedProp(room, "Antorcha_D", new Vector2(4f, 5.8f), spr["Prop_Torch"], 5, false, RetroAnimator2D.TipoAnimacion.Antorcha);

            // Estructuras y Props 16-Bit por Sala
            switch (roomId)
            {
                case 1: // Vestíbulo
                    for (int y = -4; y <= 4; y++) CreateDecor2D(room, $"AlfR_{y}", new Vector2(0, y), spr["Tile_CarpetRed"], 1, false);
                    CreateDecor2D(room, "Tapiz_I", new Vector2(-2.5f, 5.85f), spr["Prop_BannerRed"], 4, false);
                    CreateDecor2D(room, "Tapiz_D", new Vector2(2.5f, 5.85f), spr["Prop_BannerRed"], 4, false);
                    CreateDecor2D(room, "Pilar_1", new Vector2(-4.5f, -3.5f), spr["Prop_Pillar"], 6, true);
                    CreateDecor2D(room, "Pilar_2", new Vector2(4.5f, -3.5f), spr["Prop_Pillar"], 6, true);
                    CreateAnimatedProp(room, "Brasero_I", new Vector2(-2.2f, 3.2f), spr["Prop_Brazier"], 6, true, RetroAnimator2D.TipoAnimacion.Antorcha);
                    CreateAnimatedProp(room, "Brasero_D", new Vector2(2.2f, 3.2f), spr["Prop_Brazier"], 6, true, RetroAnimator2D.TipoAnimacion.Antorcha);
                    CreateDecor2D(room, "Altar_Curacion", new Vector2(-3.8f, 0.5f), spr["Prop_Altar"], 6, true);

                    var mGO = CreateDecor2D(room, "NPC_Mercader", new Vector2(3.8f, 0.5f), spr["NPC_Merchant"], 8, true);
                    var mAnim = mGO.AddComponent<RetroAnimator2D>(); mAnim.tipo = RetroAnimator2D.TipoAnimacion.PersonajeBob;
                    var trig = mGO.AddComponent<CircleCollider2D>(); trig.isTrigger = true; trig.radius = 1.6f;
                    mercader = mGO.AddComponent<MerchantNPC2D>();
                    break;

                case 2: // Corredor
                    CreateDecor2D(room, "Caja_1", new Vector2(-4.5f, -4f), spr["Prop_Crate"], 6, true);
                    CreateDecor2D(room, "Caja_2", new Vector2(-3.5f, -4.2f), spr["Prop_Crate"], 6, true);
                    CreateDecor2D(room, "Huesos_1", new Vector2(3.8f, 3.2f), spr["Prop_Bones"], 2, false);
                    CreateDecor2D(room, "Huesos_2", new Vector2(-3.2f, 3.8f), spr["Prop_Bones"], 2, false);
                    break;

                case 3: // Armería
                    CreateDecor2D(room, "Tapiz_A1", new Vector2(-2.5f, 5.85f), spr["Prop_BannerRed"], 4, false);
                    CreateDecor2D(room, "Yunque", new Vector2(3.5f, -3.5f), spr["Prop_Anvil"], 6, true);
                    CreateDecor2D(room, "Caja_A1", new Vector2(-4.2f, 3.8f), spr["Prop_Crate"], 6, true);
                    chests.Add(CreateChest2D(room, "Cofre de la Armería", new Vector2(3.5f, 3.5f), spr));
                    break;

                case 4: // Alquimia
                    CreateDecor2D(room, "Libreria_1", new Vector2(-4.5f, 4.5f), spr["Prop_Bookshelf"], 6, true);
                    CreateDecor2D(room, "Libreria_2", new Vector2(4.5f, 4.5f), spr["Prop_Bookshelf"], 6, true);
                    CreateDecor2D(room, "Mesa_Alquimia", new Vector2(-3.5f, -3.5f), spr["Prop_AlchemyTable"], 6, true);
                    break;

                case 5: // Antecámara Real
                    for (int y = -4; y <= 4; y++) CreateDecor2D(room, $"AlfP_{y}", new Vector2(0, y), spr["Tile_CarpetPurple"], 1, false);
                    CreateDecor2D(room, "TapizP_I", new Vector2(-2.5f, 5.85f), spr["Prop_BannerPurple"], 4, false);
                    CreateDecor2D(room, "TapizP_D", new Vector2(2.5f, 5.85f), spr["Prop_BannerPurple"], 4, false);
                    CreateDecor2D(room, "PilarR_1", new Vector2(-3.5f, 2.5f), spr["Prop_Pillar"], 6, true);
                    CreateDecor2D(room, "PilarR_2", new Vector2(3.5f, 2.5f), spr["Prop_Pillar"], 6, true);
                    CreateAnimatedProp(room, "BraseroR_1", new Vector2(-3.5f, -2.5f), spr["Prop_Brazier"], 6, true, RetroAnimator2D.TipoAnimacion.Antorcha);
                    CreateAnimatedProp(room, "BraseroR_2", new Vector2(3.5f, -2.5f), spr["Prop_Brazier"], 6, true, RetroAnimator2D.TipoAnimacion.Antorcha);
                    break;

                case 6: // Tesorería Real
                    for (int y = -4; y <= 2; y++) CreateDecor2D(room, $"AlfT_{y}", new Vector2(0, y), spr["Tile_CarpetRed"], 1, false);
                    CreateAnimatedProp(room, "Oro_1", new Vector2(-3.5f, 3.2f), spr["Prop_GoldPile"], 6, true, RetroAnimator2D.TipoAnimacion.BrilloTesoro);
                    CreateAnimatedProp(room, "Oro_2", new Vector2(3.5f, 3.2f), spr["Prop_GoldPile"], 6, true, RetroAnimator2D.TipoAnimacion.BrilloTesoro);
                    CreateAnimatedProp(room, "Oro_3", new Vector2(-3.8f, -2.2f), spr["Prop_GoldPile"], 6, true, RetroAnimator2D.TipoAnimacion.BrilloTesoro);
                    CreateAnimatedProp(room, "Oro_4", new Vector2(3.8f, -2.2f), spr["Prop_GoldPile"], 6, true, RetroAnimator2D.TipoAnimacion.BrilloTesoro);
                    chests.Add(CreateChest2D(room, "Cofre del Tesoro Real", new Vector2(0f, 2.8f), spr));
                    break;

                case 7: // Catacumbas del Este
                    CreateDecor2D(room, "Huesos_C1", new Vector2(-3.5f, 3.5f), spr["Prop_Bones"], 2, false);
                    CreateDecor2D(room, "Huesos_C2", new Vector2(3.2f, -3.2f), spr["Prop_Bones"], 2, false);
                    CreateDecor2D(room, "Pilar_C1", new Vector2(-3.5f, -3.5f), spr["Prop_Pillar"], 6, true);
                    CreateDecor2D(room, "Caja_C1", new Vector2(4.2f, 3.8f), spr["Prop_Crate"], 6, true);
                    break;

                case 8: // Santuario Oculto
                    CreateDecor2D(room, "Libreria_S1", new Vector2(-4.2f, 4.2f), spr["Prop_Bookshelf"], 6, true);
                    CreateDecor2D(room, "Altar_S", new Vector2(0f, -3.2f), spr["Prop_Altar"], 6, true);
                    chests.Add(CreateChest2D(room, "Cofre del Santuario 1", new Vector2(-2.5f, 2.5f), spr));
                    chests.Add(CreateChest2D(room, "Cofre del Santuario 2", new Vector2(2.5f, 2.5f), spr));
                    break;
            }
        }

        private static void AddDoor2D(Transform room, string dir, string dest, Vector2 pos, Dictionary<string, Sprite> spr, bool locked, List<RoomDoor2D> list, ref RoomDoor2D puertaTesoreria)
        {
            var go = new GameObject($"Puerta_{dir}");
            go.transform.SetParent(room, false);
            go.transform.localPosition = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = locked ? spr["Door_Locked"] : spr["Door_Open"];
            sr.sortingOrder = 4;

            // 1) Barrera física sólida (isTrigger = false) en TODAS las puertas para impedir salir caminando
            var block = new GameObject("Barrera_Solida");
            block.transform.SetParent(go.transform, false);
            var bc = block.AddComponent<BoxCollider2D>();
            bc.isTrigger = false;
            bool esVertical = (dir == "NORTE" || dir == "SUR");
            bc.size = esVertical ? new Vector2(3.2f, 1.0f) : new Vector2(1.0f, 3.2f);

            // 2) Zona de interacción separada (isTrigger = true) ligeramente más grande frente a la puerta
            var trig = go.AddComponent<BoxCollider2D>();
            trig.isTrigger = true;
            trig.size = new Vector2(3.2f, 3.2f);

            // 3) Cartel flotante limpio sobre la puerta: [E] Entrar a <Nombre>
            var cartelGO = new GameObject("Cartel_Flotante_E");
            cartelGO.transform.SetParent(go.transform, false);
            cartelGO.transform.localPosition = new Vector3(0f, 1.05f, 0f);
            cartelGO.transform.localScale = Vector3.one * 0.015f;
            var cCanvas = cartelGO.AddComponent<Canvas>();
            cCanvas.renderMode = RenderMode.WorldSpace;
            cCanvas.sortingOrder = 20;
            cartelGO.GetComponent<RectTransform>().sizeDelta = new Vector2(320, 44);
            var cBg = cartelGO.AddComponent<Image>();
            cBg.color = new Color(0.05f, 0.07f, 0.16f, 0.90f);
            cBg.raycastTarget = false;

            var cTxtGO = new GameObject("Txt");
            cTxtGO.transform.SetParent(cartelGO.transform, false);
            var cRt = cTxtGO.AddComponent<RectTransform>();
            cRt.anchorMin = Vector2.zero; cRt.anchorMax = Vector2.one;
            cRt.offsetMin = Vector2.zero; cRt.offsetMax = Vector2.zero;
            var cTxt = cTxtGO.AddComponent<Text>();
            cTxt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            cTxt.fontSize = 18;
            cTxt.fontStyle = FontStyle.Bold;
            cTxt.alignment = TextAnchor.MiddleCenter;
            cTxt.color = new Color(0.98f, 0.84f, 0.28f);
            cTxt.raycastTarget = false;
            cTxt.text = $"[E] Entrar a {dest}";
            cartelGO.SetActive(false);

            var comp = go.AddComponent<RoomDoor2D>();
            comp.direccion = dir;
            comp.salaDestinoNombre = dest;
            comp.esPuertaBloqueada = locked;
            comp.barreraSolida = bc;
            comp.puertaVisual = sr;
            comp.spriteAbierta = spr["Door_Open"];
            comp.cartelFlotante = cartelGO;
            comp.textoCartelFlotante = cTxt;

            if (locked) puertaTesoreria = comp;
            list.Add(comp);
        }

        private static GameObject CreateDecor2D(Transform parent, string name, Vector2 pos, Sprite sprite, int order, bool solid)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            if (solid) go.AddComponent<BoxCollider2D>().isTrigger = false;
            return go;
        }

        private static GameObject CreateAnimatedProp(Transform parent, string name, Vector2 pos, Sprite sprite, int order, bool solid, RetroAnimator2D.TipoAnimacion tipo)
        {
            var go = CreateDecor2D(parent, name, pos, sprite, order, solid);
            go.AddComponent<RetroAnimator2D>().tipo = tipo;
            return go;
        }

        private static ChestInteractable2D CreateChest2D(Transform parent, string nombre, Vector2 pos, Dictionary<string, Sprite> spr)
        {
            var go = CreateAnimatedProp(parent, nombre.Replace(" ", "_"), pos, spr["Prop_ChestClosed"], 6, true, RetroAnimator2D.TipoAnimacion.BrilloTesoro);
            var trig = go.AddComponent<CircleCollider2D>(); trig.isTrigger = true; trig.radius = 1.4f;
            var c = go.AddComponent<ChestInteractable2D>();
            c.nombreCofre = nombre;
            c.spriteRenderer = go.GetComponent<SpriteRenderer>();
            c.spriteAbierto = spr["Prop_ChestOpen"];
            return c;
        }

        private static void WireMultiframeAnimator(EnemyAnimator2D anim, Dictionary<string, Sprite> spr, string prefix, GameObject alertIcon, bool floating)
        {
            var so = new SerializedObject(anim);
            AssignSpriteArray(so, "idleFrames", spr, prefix, "Idle", 4);
            AssignSpriteArray(so, "walkFrames", spr, prefix, "Walk", 4);
            AssignSpriteArray(so, "attackFrames", spr, prefix, "Attack", 3);
            if (alertIcon != null) so.FindProperty("iconoAlertaTelegraph").objectReferenceValue = alertIcon;
            so.FindProperty("esFlotante").boolValue = floating;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AssignSpriteArray(SerializedObject so, string propName, Dictionary<string, Sprite> spr, string prefix, string animType, int count)
        {
            var prop = so.FindProperty(propName);
            if (prop == null) return;
            prop.arraySize = count;
            for (int i = 0; i < count; i++)
            {
                string key = $"{prefix}_{animType}_{i}";
                prop.GetArrayElementAtIndex(i).objectReferenceValue = spr.TryGetValue(key, out Sprite s) ? s : null;
            }
        }

        private static EnemyAI2D BuildEnemy2D(Transform parent, int id, int salaId, string nombre, int hp, int dano, float vel, float rango, float cd, Vector2 pos, Vector2 centroSala, string spritePrefix, Dictionary<string, Sprite> spr, bool flotante)
        {
            var go = new GameObject($"Enemigo2D_{id}_{nombre.Replace(" ", "_")}");
            go.transform.SetParent(parent);
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = spr[$"{spritePrefix}_Idle_0"];
            sr.sortingOrder = 9;
            go.AddComponent<CircleCollider2D>().radius = 0.42f;
            go.AddComponent<Rigidbody2D>();

            // Icono de alerta (!) para telegrafiado de ataque
            var alertGO = new GameObject("Icono_Telegraph");
            alertGO.transform.SetParent(go.transform, false);
            alertGO.transform.localPosition = new Vector3(0f, 1.15f, 0f);
            alertGO.transform.localScale = Vector3.one * 1.1f;
            var alertSr = alertGO.AddComponent<SpriteRenderer>();
            alertSr.sprite = spr["UI_TelegraphAlert"];
            alertSr.sortingOrder = 14;
            alertGO.SetActive(false);

            var eAnim = go.AddComponent<EnemyAnimator2D>();
            var eDmg = go.AddComponent<DamageFeedback2D>();
            var eDmgSo = new SerializedObject(eDmg);
            eDmgSo.FindProperty("spriteRenderer").objectReferenceValue = sr;
            eDmgSo.FindProperty("rb").objectReferenceValue = go.GetComponent<Rigidbody2D>();
            eDmgSo.FindProperty("esHeroe").boolValue = false;
            eDmgSo.ApplyModifiedPropertiesWithoutUndo();

            WireMultiframeAnimator(eAnim, spr, spritePrefix, alertGO, flotante);

            var ring = new GameObject("TargetRing");
            ring.transform.SetParent(go.transform, false);
            ring.transform.localPosition = new Vector3(0, -0.35f, 0);
            ring.transform.localScale = Vector3.one * 1.3f;
            var rSr = ring.AddComponent<SpriteRenderer>();
            rSr.sprite = spr["FX_TargetRing"];
            rSr.sortingOrder = 5;
            ring.SetActive(false);

            var hpBg = new GameObject("HP_Bar_Bg");
            hpBg.transform.SetParent(go.transform, false);
            hpBg.transform.localPosition = new Vector3(0, 0.72f, 0);
            hpBg.transform.localScale = new Vector3(7.5f, 1.1f, 1f);
            var bgSr = hpBg.AddComponent<SpriteRenderer>();
            bgSr.sprite = spr["UI_PixelBar"];
            bgSr.color = new Color(0.06f, 0.06f, 0.1f, 0.92f);
            bgSr.sortingOrder = 11;

            var hpFill = new GameObject("HP_Bar_Fill");
            hpFill.transform.SetParent(hpBg.transform, false);
            hpFill.transform.localPosition = Vector3.zero;
            var fSr = hpFill.AddComponent<SpriteRenderer>();
            fSr.sprite = spr["UI_PixelBar"];
            fSr.color = new Color(0.92f, 0.18f, 0.18f, 1f);
            fSr.sortingOrder = 12;

            var ai = go.AddComponent<EnemyAI2D>();
            ai.idEnemigo = id; ai.salaId = salaId; ai.nombreEnemigo = nombre;
            ai.puntosVidaActual = hp; ai.puntosVidaMax = hp; ai.danoAtaque = dano;
            ai.velocidadMovimiento = vel; ai.rangoAtaque = rango; ai.cooldownAtaque = cd;
            ai.centroSala = centroSala;

            var so = new SerializedObject(ai);
            so.FindProperty("enemyAnimator").objectReferenceValue = eAnim;
            so.FindProperty("damageFeedback").objectReferenceValue = eDmg;
            so.FindProperty("anilloObjetivo").objectReferenceValue = ring;
            so.FindProperty("barraVidaFill").objectReferenceValue = hpFill.transform;
            so.ApplyModifiedPropertiesWithoutUndo();
            return ai;
        }

        private static void BuildAndWireUI2D(
            GameManager2D gm, PlayerController2D player, CameraFollow2D camFollow,
            Dictionary<string, Sprite> spr, GeneratedUISprites uiSpr,
            EnemyAI2D[] enemies, RoomDoor2D puertaTesoreria,
            List<RoomDoor2D> doors, List<ChestInteractable2D> chests, MerchantNPC2D mercader)
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Color oro = new Color(0.98f, 0.82f, 0.28f);

            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();

            var canvasGO = new GameObject("Canvas_Mazmorra2D_Retro");
            var canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = true;
            var sc = canvasGO.AddComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1920, 1080);
            sc.matchWidthOrHeight = 0.5f;
            canvasGO.AddComponent<GraphicRaycaster>();
            Transform root = canvasGO.transform;

            // --- HUD CONTAINER ---
            var hudC = Stretch("HUD_Container", root, Vector2.zero, Vector2.one);
            var hudCg = hudC.AddComponent<CanvasGroup>();

            // HUD Jugador Top-Left (Marco 16-Bit Azul/Oro)
            var hud = Panel("01_HUD_Jugador", hudC.transform, uiSpr.PanelDark, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -20), new Vector2(400, 214));
            VLG(hud, 18, 8);
            var txtCab = Txt("Txt_Cab", hud.transform, font, "Héroe | GUERRERO | Nv. 1", 19, TextAnchor.MiddleLeft, oro, 28, true);
            var (slHP, txtHP) = Bar("Bar_HP", hud.transform, font, new Color(0.86f, 0.16f, 0.20f), "HP: 120/120", 28);
            var (slMP, txtMP) = Bar("Bar_MP", hud.transform, font, new Color(0.18f, 0.50f, 0.96f), "MP: 30/30", 26);
            var (slXP, _) = Bar("Bar_XP", hud.transform, font, new Color(0.62f, 0.30f, 0.94f), "EXP", 16);
            var txtRec = Txt("Txt_Rec", hud.transform, font, "Oro: 50 | EXP: 0 | Sala 1", 14, TextAnchor.MiddleLeft, Color.white, 24);

            // Minimapa Retro Radar 8 Salas Top-Right (con líneas conectoras)
            var mini = Panel("02_Minimapa_8Salas", hudC.transform, uiSpr.PanelDark, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-20, -20), new Vector2(310, 240));
            VLG(mini, 16, 8);
            Txt("Lbl_Mini", mini.transform, font, "★ RADAR 8 SALAS ★", 15, TextAnchor.MiddleCenter, oro, 22, true);
            var gridC = new GameObject("Grid_Salas"); gridC.transform.SetParent(mini.transform, false);
            gridC.AddComponent<RectTransform>(); gridC.AddComponent<LayoutElement>().preferredHeight = 166;
            // Conectores visuales entre salas
            CreateMapLine(gridC.transform, new Vector2(0, -37), new Vector2(6, 20));     // S1-S2
            CreateMapLine(gridC.transform, new Vector2(0, -18), new Vector2(216, 6));    // S8-S4-S2-S3-S7
            CreateMapLine(gridC.transform, new Vector2(-54, 20), new Vector2(6, 76));    // S4-S5-S6

            var celdas = new Image[8];
            Vector2[] mapPos = { new Vector2(0, -56), new Vector2(0, -18), new Vector2(54, -18), new Vector2(-54, -18), new Vector2(-54, 20), new Vector2(-54, 58), new Vector2(108, -18), new Vector2(-108, -18) };
            for (int i = 0; i < 8; i++)
            {
                var cGO = new GameObject($"S{i + 1}"); cGO.transform.SetParent(gridC.transform, false);
                var rt = cGO.AddComponent<RectTransform>(); rt.anchoredPosition = mapPos[i]; rt.sizeDelta = new Vector2(44, 28);
                var img = cGO.AddComponent<Image>(); img.color = new Color(0.22f, 0.26f, 0.38f); img.raycastTarget = false;
                var lGO = Stretch("L", cGO.transform, Vector2.zero, Vector2.one);
                var lt = lGO.AddComponent<Text>(); lt.font = font; lt.fontSize = 13; lt.fontStyle = FontStyle.Bold; lt.alignment = TextAnchor.MiddleCenter; lt.color = Color.white; lt.text = $"S{i + 1}"; lt.raycastTarget = false;
                celdas[i] = img;
            }

            // Banner Sala + Banner Interacción Top-Center
            var bSala = Panel("07_Banner_Sala", hudC.transform, uiSpr.PanelDark, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -20), new Vector2(540, 78));
            VLG(bSala, 12, 4);
            var bSalaCg = bSala.AddComponent<CanvasGroup>(); bSalaCg.alpha = 0f; bSalaCg.blocksRaycasts = false;
            var txtBSalaT = Txt("T", bSala.transform, font, "VESTÍBULO", 22, TextAnchor.MiddleCenter, oro, 30, true);
            var txtBSalaS = Txt("S", bSala.transform, font, "Sala 1", 14, TextAnchor.MiddleCenter, Color.white, 20);

            var bInt = Panel("Banner_Interaccion", hudC.transform, uiSpr.PanelDark, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -106), new Vector2(540, 48));
            VLG(bInt, 10, 0);
            var txtBInt = Txt("T", bInt.transform, font, "", 15, TextAnchor.MiddleCenter, oro, 26, true);
            bInt.SetActive(false);

            // Consola Narrativa estilo Caja de Diálogo RPG 16-Bit Bottom-Left
            var cons = Panel("03_Consola_Narrativa", hudC.transform, uiSpr.PanelDark, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(20, 20), new Vector2(700, 224));
            VLG(cons, 18, 6);
            Txt("Tit_Cons", cons.transform, font, "◆ CRÓNICA DE LA MAZMORRA ◆", 15, TextAnchor.MiddleLeft, oro, 22, true);
            var (scrCons, txtCons) = ScrollText("Scr_Cons", cons.transform, font, 156);

            // Panel Acciones Bottom-Right
            var acc = Panel("04_Panel_Acciones", hudC.transform, uiSpr.PanelDark, new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-20, 20), new Vector2(364, 264));
            VLG(acc, 16, 8);
            var gGO = new GameObject("Cruceta"); gGO.transform.SetParent(acc.transform, false);
            gGO.AddComponent<RectTransform>(); gGO.AddComponent<LayoutElement>().preferredHeight = 132;
            var glg = gGO.AddComponent<GridLayoutGroup>(); glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount; glg.constraintCount = 3; glg.cellSize = new Vector2(102, 38); glg.spacing = new Vector2(6, 6);
            Spacer(gGO.transform); var btnN = Btn("Btn_N", gGO.transform, font, "Norte", uiSpr); Spacer(gGO.transform);
            var btnO = Btn("Btn_O", gGO.transform, font, "Oeste", uiSpr); var btnMir = Btn("Btn_Mir", gGO.transform, font, "Mirar", uiSpr); var btnE = Btn("Btn_E", gGO.transform, font, "Este", uiSpr);
            Spacer(gGO.transform); var btnS = Btn("Btn_S", gGO.transform, font, "Sur", uiSpr); Spacer(gGO.transform);

            var r1 = HRow("R1", acc.transform, 40, 8);
            var btnAtk = Btn("Btn_Atk", r1.transform, font, "Atacar", uiSpr, new Color(0.92f, 0.26f, 0.26f));
            var btnSave = Btn("Btn_Save", r1.transform, font, "Guardar Nube", uiSpr, new Color(0.32f, 0.56f, 0.96f));
            var r2 = HRow("R2", acc.transform, 40, 8);
            var btnInv = Btn("Btn_Inv", r2.transform, font, "Inventario (I)", uiSpr, oro);
            var btnMis = Btn("Btn_Mis", r2.transform, font, "Misiones (M)", uiSpr);

            // --- MODAL LOGIN 16-BIT RETRO ---
            var login = Stretch("05_Modal_Login", root, Vector2.zero, Vector2.one);
            login.AddComponent<Image>().color = new Color(0.03f, 0.04f, 0.09f, 0.97f);
            var lCard = Panel("Card_Login", login.transform, uiSpr.PanelDark, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(840, 640));
            VLG(lCard, 28, 14);
            var tit = Txt("Tit_Login", lCard.transform, font, "★ LA MAZMORRA DE SOMBRAS ★", 34, TextAnchor.MiddleCenter, oro, 46, true);
            tit.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(3, -3);
            Txt("Sub_Retro", lCard.transform, font, "16-BIT RETRO EDITION  •  MYSQL 8.0+ ENGINE", 14, TextAnchor.MiddleCenter, new Color(0.68f, 0.84f, 1f), 22, true);

            var bodyRow = HRow("Body", lCard.transform, 410, 20);
            var colL = new GameObject("ColIzq"); colL.transform.SetParent(bodyRow.transform, false); colL.AddComponent<RectTransform>(); colL.AddComponent<LayoutElement>().flexibleWidth = 1.4f; VLG(colL, 4, 10);
            var (inpNick, outNick) = InputBox("Input_Nick", colL.transform, font, "Escribe el nombre de tu héroe...", uiSpr.InputFieldBg);
            var cRow = HRow("Clases", colL.transform, 46, 8);
            var (btnG, outG) = ClassBtn("Btn_G", cRow.transform, font, "Guerrero", uiSpr);
            var (btnM, outM) = ClassBtn("Btn_M", cRow.transform, font, "Mago", uiSpr);
            var (btnP, outP) = ClassBtn("Btn_P", cRow.transform, font, "Pícaro", uiSpr);
            var (stHP, _) = Bar("St_HP", colL.transform, font, new Color(0.86f, 0.16f, 0.20f), "Salud (HP)", 24);
            var (stMP, _) = Bar("St_MP", colL.transform, font, new Color(0.18f, 0.50f, 0.96f), "Maná (MP)", 24);
            var (stFue, _) = Bar("St_F", colL.transform, font, new Color(0.95f, 0.48f, 0.16f), "Fuerza", 22);
            var (stInt, _) = Bar("St_I", colL.transform, font, new Color(0.30f, 0.78f, 1.0f), "Inteligencia", 22);
            var (stAgi, _) = Bar("St_A", colL.transform, font, new Color(0.24f, 0.88f, 0.50f), "Agilidad", 22);
            var txtDesc = Txt("Desc", colL.transform, font, "", 14, TextAnchor.MiddleLeft, Color.white, 36);
            var btnEntrar = Btn("Btn_Entrar", colL.transform, font, "▶ PRESS ENTER — FORJAR HÉROE", uiSpr, oro, 52);
            var txtStLogin = Txt("St_Login", colL.transform, font, "", 14, TextAnchor.MiddleCenter, new Color(1f, 0.78f, 0.4f), 26);

            var colR = new GameObject("ColDer"); colR.transform.SetParent(bodyRow.transform, false); colR.AddComponent<RectTransform>(); colR.AddComponent<LayoutElement>().flexibleWidth = 0.85f; VLG(colR, 10, 12);
            var prevGO = new GameObject("Preview2D"); prevGO.transform.SetParent(colR.transform, false); prevGO.AddComponent<RectTransform>(); prevGO.AddComponent<LayoutElement>().preferredHeight = 250;
            var imgPrev = prevGO.AddComponent<Image>(); imgPrev.sprite = spr["Hero_Guerrero"]; imgPrev.preserveAspect = true; imgPrev.raycastTarget = false;
            var mysqlRow = HRow("MySQL_Row", colR.transform, 32, 8);
            var dotGO = new GameObject("Dot"); dotGO.transform.SetParent(mysqlRow.transform, false); dotGO.AddComponent<RectTransform>();
            var dle = dotGO.AddComponent<LayoutElement>(); dle.minWidth = 14; dle.preferredWidth = 14; dle.preferredHeight = 14;
            var imgDot = dotGO.AddComponent<Image>(); imgDot.color = Color.yellow; imgDot.raycastTarget = false;
            var txtMySQL = Txt("Txt_MySQL", mysqlRow.transform, font, "Comprobando MySQL...", 13, TextAnchor.MiddleLeft, Color.white, 24);
            Txt("Help", lCard.transform, font, "[A/D o ←/→] Clase  •  [TAB] Campo  •  [ENTER] Jugar  •  [I] Inventario  •  [M] Misiones", 13, TextAnchor.MiddleCenter, oro, 22, true);

            // --- MODAL INVENTARIO CENTRADO (760x520) ---
            var modInv = Stretch("06_Ventana_Inventario", root, Vector2.zero, Vector2.one);
            modInv.AddComponent<Image>().color = new Color(0, 0, 0, 0.62f);
            var btnBgInv = modInv.AddComponent<Button>(); btnBgInv.transition = Selectable.Transition.None;
            var invP = Panel("Panel_Inv", modInv.transform, uiSpr.PanelDark, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760, 520));
            invP.GetComponent<Image>().raycastTarget = true; VLG(invP, 22, 12);
            var invH = HRow("Hdr", invP.transform, 44, 10);
            Txt("T_Inv", invH.transform, font, "INVENTARIO DEL HÉROE", 22, TextAnchor.MiddleLeft, oro, 40, true).GetComponent<LayoutElement>().flexibleWidth = 1f;
            var txtOroInv = Txt("Oro_Inv", invH.transform, font, "Oro: 50", 17, TextAnchor.MiddleRight, oro, 40, true);
            var btnXInv = Btn("Btn_X", invH.transform, font, "X", uiSpr, new Color(0.88f, 0.22f, 0.22f), 40);
            btnXInv.GetComponent<LayoutElement>().preferredWidth = 46;
            var (scrInv, _) = ScrollText("Scr_Inv", invP.transform, font, 400);
            Object.DestroyImmediate(scrInv.content.GetChild(0).gameObject);
            modInv.SetActive(false);

            // --- MODAL MISIONES ---
            var modMis = Stretch("08_Ventana_Misiones", root, Vector2.zero, Vector2.one);
            modMis.AddComponent<Image>().color = new Color(0, 0, 0, 0.62f);
            var misP = Panel("Panel_Mis", modMis.transform, uiSpr.PanelDark, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(680, 440));
            misP.GetComponent<Image>().raycastTarget = true; VLG(misP, 22, 12);
            var misH = HRow("HdrM", misP.transform, 42, 10);
            Txt("T_Mis", misH.transform, font, "MISIONES DE LA MAZMORRA", 22, TextAnchor.MiddleLeft, oro, 38, true).GetComponent<LayoutElement>().flexibleWidth = 1f;
            var btnXMis = Btn("Btn_XM", misH.transform, font, "X", uiSpr, new Color(0.88f, 0.22f, 0.22f), 38);
            var (_, txtMisList) = ScrollText("Scr_Mis", misP.transform, font, 330);
            modMis.SetActive(false);

            // --- MODAL TIENDA MERCADER ---
            var modShop = Stretch("09_Ventana_Mercader", root, Vector2.zero, Vector2.one);
            modShop.AddComponent<Image>().color = new Color(0, 0, 0, 0.62f);
            var shopP = Panel("Panel_Shop", modShop.transform, uiSpr.PanelDark, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560, 380));
            shopP.GetComponent<Image>().raycastTarget = true; VLG(shopP, 22, 12);
            var shopH = HRow("HdrS", shopP.transform, 42, 10);
            Txt("T_Shop", shopH.transform, font, "MERCADER ERRANTE", 22, TextAnchor.MiddleLeft, oro, 38, true).GetComponent<LayoutElement>().flexibleWidth = 1f;
            var txtOroShop = Txt("Oro_S", shopH.transform, font, "Tu Oro: 50", 16, TextAnchor.MiddleRight, oro, 38, true);
            var btnXShop = Btn("Btn_XS", shopH.transform, font, "X", uiSpr, new Color(0.88f, 0.22f, 0.22f), 38);
            var btnBuyHP = Btn("Buy_HP", shopP.transform, font, "Comprar Poción de Salud (+30 HP) — 20 Oro", uiSpr, new Color(0.20f, 0.64f, 0.32f), 46);
            var btnBuyMP = Btn("Buy_MP", shopP.transform, font, "Comprar Elixir de Maná (+40 MP) — 25 Oro", uiSpr, new Color(0.20f, 0.48f, 0.88f), 46);
            var btnBuySw = Btn("Buy_Sw", shopP.transform, font, "Comprar Espada de Acero Sombrío — 60 Oro", uiSpr, new Color(0.80f, 0.24f, 0.24f), 46);
            var txtStShop = Txt("St_Shop", shopP.transform, font, "", 15, TextAnchor.MiddleCenter, Color.white, 30);
            modShop.SetActive(false);

            // Vignette roja de daño en bordes del Canvas (exclusiva para el Héroe, raycastTarget = false)
            var vigGO = Stretch("Vignette_Dano_Heroe", root, Vector2.zero, Vector2.one);
            var vigImg = vigGO.AddComponent<Image>();
            vigImg.color = new Color(0.95f, 0.12f, 0.14f, 0f);
            vigImg.raycastTarget = false;
            vigGO.SetActive(false);

            // Overlay sutil de Scanlines CRT (raycastTarget = false para no interferir jamás)
            var scanGO = Stretch("Retro_Scanlines_CRT", root, Vector2.zero, Vector2.one);
            var scanImg = scanGO.AddComponent<Image>();
            scanImg.sprite = spr["UI_Scanlines"];
            scanImg.type = Image.Type.Tiled;
            scanImg.raycastTarget = false;

            // --- ENLAZADO SERIALIZEDOBJECT ---
            var heroDmgComp = player.GetComponent<DamageFeedback2D>();
            if (heroDmgComp != null)
            {
                var hdSo = new SerializedObject(heroDmgComp);
                hdSo.FindProperty("spriteRenderer").objectReferenceValue = player.GetComponent<SpriteRenderer>();
                hdSo.FindProperty("rb").objectReferenceValue = player.GetComponent<Rigidbody2D>();
                hdSo.FindProperty("esHeroe").boolValue = true;
                hdSo.FindProperty("cameraFollow").objectReferenceValue = camFollow;
                hdSo.FindProperty("vignetteDanoUI").objectReferenceValue = vigImg;
                hdSo.ApplyModifiedPropertiesWithoutUndo();
            }

            var cSo = new SerializedObject(camFollow);
            cSo.FindProperty("target").objectReferenceValue = player.transform;
            cSo.FindProperty("playerController").objectReferenceValue = player;
            cSo.ApplyModifiedPropertiesWithoutUndo();

            var pSo = new SerializedObject(player);
            pSo.FindProperty("cameraFollow").objectReferenceValue = camFollow;
            pSo.FindProperty("heroAnimator").objectReferenceValue = player.GetComponent<EnemyAnimator2D>();
            pSo.FindProperty("damageFeedback").objectReferenceValue = heroDmgComp;
            pSo.FindProperty("dashTrail").objectReferenceValue = player.GetComponent<TrailRenderer>();
            pSo.FindProperty("gameManager").objectReferenceValue = gm;
            AssignSpriteArray(pSo, "guerreroIdle", spr, "Hero_Guerrero", "Idle", 4);
            AssignSpriteArray(pSo, "guerreroWalk", spr, "Hero_Guerrero", "Walk", 4);
            AssignSpriteArray(pSo, "guerreroAttack", spr, "Hero_Guerrero", "Attack", 3);
            AssignSpriteArray(pSo, "magoIdle", spr, "Hero_Mago", "Idle", 4);
            AssignSpriteArray(pSo, "magoWalk", spr, "Hero_Mago", "Walk", 4);
            AssignSpriteArray(pSo, "magoAttack", spr, "Hero_Mago", "Attack", 3);
            AssignSpriteArray(pSo, "picaroIdle", spr, "Hero_Picaro", "Idle", 4);
            AssignSpriteArray(pSo, "picaroWalk", spr, "Hero_Picaro", "Walk", 4);
            AssignSpriteArray(pSo, "picaroAttack", spr, "Hero_Picaro", "Attack", 3);
            pSo.ApplyModifiedPropertiesWithoutUndo();

            foreach (var e in enemies) { var eSo = new SerializedObject(e); eSo.FindProperty("gameManager").objectReferenceValue = gm; eSo.FindProperty("jugadorTransform").objectReferenceValue = player.transform; eSo.ApplyModifiedPropertiesWithoutUndo(); }
            foreach (var d in doors) { var dSo = new SerializedObject(d); dSo.FindProperty("gameManager").objectReferenceValue = gm; dSo.ApplyModifiedPropertiesWithoutUndo(); }
            foreach (var c in chests) { var chSo = new SerializedObject(c); chSo.FindProperty("gameManager").objectReferenceValue = gm; chSo.ApplyModifiedPropertiesWithoutUndo(); }
            if (mercader != null) { var mSo = new SerializedObject(mercader); mSo.FindProperty("gameManager").objectReferenceValue = gm; mSo.ApplyModifiedPropertiesWithoutUndo(); }

            var gmSo = new SerializedObject(gm);
            gmSo.FindProperty("playerController").objectReferenceValue = player;
            gmSo.FindProperty("cameraFollow").objectReferenceValue = camFollow;
            gmSo.FindProperty("puertaTesoreria").objectReferenceValue = puertaTesoreria;
            gmSo.FindProperty("fxSwordSlash").objectReferenceValue = spr["FX_SwordSlash"];
            gmSo.FindProperty("fxMagicBolt").objectReferenceValue = spr["FX_MagicBolt"];
            var eArr = gmSo.FindProperty("enemigosEnEscena"); eArr.arraySize = enemies.Length;
            for (int i = 0; i < enemies.Length; i++) eArr.GetArrayElementAtIndex(i).objectReferenceValue = enemies[i];

            gmSo.FindProperty("panelModalLogin").objectReferenceValue = login;
            gmSo.FindProperty("hudContainerGroup").objectReferenceValue = hudCg;
            gmSo.FindProperty("inputNickname").objectReferenceValue = inpNick;
            gmSo.FindProperty("nicknameOutline").objectReferenceValue = outNick;
            gmSo.FindProperty("btnClaseGuerrero").objectReferenceValue = btnG;
            gmSo.FindProperty("btnClaseMago").objectReferenceValue = btnM;
            gmSo.FindProperty("btnClasePicaro").objectReferenceValue = btnP;
            gmSo.FindProperty("outlineGuerrero").objectReferenceValue = outG;
            gmSo.FindProperty("outlineMago").objectReferenceValue = outM;
            gmSo.FindProperty("outlinePicaro").objectReferenceValue = outP;
            gmSo.FindProperty("imgPreviewHeroe2D").objectReferenceValue = imgPrev;
            gmSo.FindProperty("sprHeroeGuerrero").objectReferenceValue = spr["Hero_Guerrero"];
            gmSo.FindProperty("sprHeroeMago").objectReferenceValue = spr["Hero_Mago"];
            gmSo.FindProperty("sprHeroePicaro").objectReferenceValue = spr["Hero_Picaro"];
            gmSo.FindProperty("statHP").objectReferenceValue = stHP;
            gmSo.FindProperty("statMP").objectReferenceValue = stMP;
            gmSo.FindProperty("statFuerza").objectReferenceValue = stFue;
            gmSo.FindProperty("statInt").objectReferenceValue = stInt;
            gmSo.FindProperty("statAgi").objectReferenceValue = stAgi;
            gmSo.FindProperty("txtDescClase").objectReferenceValue = txtDesc;
            gmSo.FindProperty("btnEntrarMazmorra").objectReferenceValue = btnEntrar;
            gmSo.FindProperty("txtEstadoLogin").objectReferenceValue = txtStLogin;
            gmSo.FindProperty("iconoEstadoMySQL").objectReferenceValue = imgDot;
            gmSo.FindProperty("txtEstadoMySQL").objectReferenceValue = txtMySQL;

            gmSo.FindProperty("txtCabeceraHeroe").objectReferenceValue = txtCab;
            gmSo.FindProperty("sliderHP").objectReferenceValue = slHP;
            gmSo.FindProperty("txtHP").objectReferenceValue = txtHP;
            gmSo.FindProperty("sliderMP").objectReferenceValue = slMP;
            gmSo.FindProperty("txtMP").objectReferenceValue = txtMP;
            gmSo.FindProperty("sliderXP").objectReferenceValue = slXP;
            gmSo.FindProperty("txtRecursos").objectReferenceValue = txtRec;
            var mArr = gmSo.FindProperty("celdasMinimapa"); mArr.arraySize = 8;
            for (int i = 0; i < 8; i++) mArr.GetArrayElementAtIndex(i).objectReferenceValue = celdas[i];

            gmSo.FindProperty("txtConsolaNarrativa").objectReferenceValue = txtCons;
            gmSo.FindProperty("scrollConsola").objectReferenceValue = scrCons;
            gmSo.FindProperty("bannerInteraccion").objectReferenceValue = bInt;
            gmSo.FindProperty("txtBannerInteraccion").objectReferenceValue = txtBInt;
            gmSo.FindProperty("bannerSalaGroup").objectReferenceValue = bSalaCg;
            gmSo.FindProperty("txtBannerSalaTitulo").objectReferenceValue = txtBSalaT;
            gmSo.FindProperty("txtBannerSalaSubtitulo").objectReferenceValue = txtBSalaS;

            gmSo.FindProperty("btnNorte").objectReferenceValue = btnN;
            gmSo.FindProperty("btnSur").objectReferenceValue = btnS;
            gmSo.FindProperty("btnEste").objectReferenceValue = btnE;
            gmSo.FindProperty("btnOeste").objectReferenceValue = btnO;
            gmSo.FindProperty("btnMirar").objectReferenceValue = btnMir;
            gmSo.FindProperty("btnAtacar").objectReferenceValue = btnAtk;
            gmSo.FindProperty("btnGuardarNube").objectReferenceValue = btnSave;
            gmSo.FindProperty("btnAbrirInventario").objectReferenceValue = btnInv;
            gmSo.FindProperty("btnAbrirMisiones").objectReferenceValue = btnMis;

            gmSo.FindProperty("modalInventario").objectReferenceValue = modInv;
            gmSo.FindProperty("btnCerrarInventarioX").objectReferenceValue = btnXInv;
            gmSo.FindProperty("btnFondoCerrarInventario").objectReferenceValue = btnBgInv;
            gmSo.FindProperty("txtOroInventario").objectReferenceValue = txtOroInv;
            gmSo.FindProperty("contenedorFilasInventario").objectReferenceValue = scrInv.content;

            gmSo.FindProperty("modalMisiones").objectReferenceValue = modMis;
            gmSo.FindProperty("btnCerrarMisionesX").objectReferenceValue = btnXMis;
            gmSo.FindProperty("txtListaMisiones").objectReferenceValue = txtMisList;

            gmSo.FindProperty("modalTienda").objectReferenceValue = modShop;
            gmSo.FindProperty("btnCerrarTiendaX").objectReferenceValue = btnXShop;
            gmSo.FindProperty("txtOroTienda").objectReferenceValue = txtOroShop;
            gmSo.FindProperty("btnComprarPocionHP").objectReferenceValue = btnBuyHP;
            gmSo.FindProperty("btnComprarPocionMP").objectReferenceValue = btnBuyMP;
            gmSo.FindProperty("btnComprarEspada").objectReferenceValue = btnBuySw;
            gmSo.FindProperty("txtEstadoTienda").objectReferenceValue = txtStShop;
            gmSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateMapLine(Transform p, Vector2 pos, Vector2 size)
        {
            var g = new GameObject("Conector"); g.transform.SetParent(p, false);
            var rt = g.AddComponent<RectTransform>(); rt.anchoredPosition = pos; rt.sizeDelta = size;
            var img = g.AddComponent<Image>(); img.color = new Color(0.88f, 0.72f, 0.28f, 0.55f); img.raycastTarget = false;
        }

        private static GameObject Stretch(string n, Transform p, Vector2 aMin, Vector2 aMax)
        {
            var g = new GameObject(n); g.transform.SetParent(p, false);
            var rt = g.AddComponent<RectTransform>(); rt.anchorMin = aMin; rt.anchorMax = aMax; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            return g;
        }
        private static GameObject Panel(string n, Transform p, Sprite s, Vector2 aMin, Vector2 aMax, Vector2 piv, Vector2 pos, Vector2 sz)
        {
            var g = new GameObject(n); g.transform.SetParent(p, false);
            var rt = g.AddComponent<RectTransform>(); rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = piv; rt.anchoredPosition = pos; rt.sizeDelta = sz;
            var img = g.AddComponent<Image>(); img.sprite = s; img.type = Image.Type.Sliced; img.raycastTarget = false;
            return g;
        }
        private static void VLG(GameObject g, int pad, float sp)
        {
            var v = g.AddComponent<VerticalLayoutGroup>(); v.padding = new RectOffset(pad, pad, pad, pad); v.spacing = sp;
            v.childControlWidth = true; v.childControlHeight = true; v.childForceExpandWidth = true; v.childForceExpandHeight = false;
        }
        private static GameObject HRow(string n, Transform p, float h, float sp)
        {
            var g = new GameObject(n); g.transform.SetParent(p, false); g.AddComponent<RectTransform>();
            var le = g.AddComponent<LayoutElement>(); le.preferredHeight = h; le.minHeight = h - 4;
            var hl = g.AddComponent<HorizontalLayoutGroup>(); hl.spacing = sp; hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = true; hl.childForceExpandHeight = true;
            return g;
        }
        private static Text Txt(string n, Transform p, Font f, string c, int sz, TextAnchor a, Color col, float h, bool bold = false)
        {
            var g = new GameObject(n); g.transform.SetParent(p, false); g.AddComponent<RectTransform>();
            var le = g.AddComponent<LayoutElement>(); le.preferredHeight = h; le.minHeight = h - 4;
            var t = g.AddComponent<Text>(); t.font = f; t.text = c; t.fontSize = sz; t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.alignment = a; t.color = col; t.supportRichText = true; t.raycastTarget = false;
            return t;
        }
        private static (Slider, Text) Bar(string n, Transform p, Font f, Color col, string lbl, float h)
        {
            var g = new GameObject(n); g.transform.SetParent(p, false); g.AddComponent<RectTransform>();
            g.AddComponent<LayoutElement>().preferredHeight = h;
            var bg = g.AddComponent<Image>(); bg.color = new Color(0.05f, 0.05f, 0.08f, 0.95f); bg.raycastTarget = false;
            var sl = g.AddComponent<Slider>(); sl.interactable = false; sl.maxValue = 100; sl.value = 100;
            var fa = Stretch("FA", g.transform, Vector2.zero, Vector2.one);
            var fl = Stretch("FL", fa.transform, Vector2.zero, Vector2.one);
            var fi = fl.AddComponent<Image>(); fi.color = col; fi.raycastTarget = false; sl.fillRect = fl.GetComponent<RectTransform>();
            var lt = Stretch("L", g.transform, Vector2.zero, Vector2.one).AddComponent<Text>();
            lt.font = f; lt.text = lbl; lt.fontSize = 13; lt.fontStyle = FontStyle.Bold; lt.alignment = TextAnchor.MiddleCenter; lt.color = Color.white; lt.raycastTarget = false;
            return (sl, lt);
        }
        private static (ScrollRect, Text) ScrollText(string n, Transform p, Font f, float h)
        {
            var g = new GameObject(n); g.transform.SetParent(p, false); g.AddComponent<RectTransform>();
            var le = g.AddComponent<LayoutElement>(); le.preferredHeight = h; le.flexibleHeight = 1f;
            g.AddComponent<Image>().color = new Color(0.03f, 0.04f, 0.09f, 0.9f); g.AddComponent<Mask>().showMaskGraphic = true;
            var sc = g.AddComponent<ScrollRect>(); sc.horizontal = false; sc.vertical = true;
            var cnt = new GameObject("Content"); cnt.transform.SetParent(g.transform, false);
            var rt = cnt.AddComponent<RectTransform>(); rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(1, 1); rt.pivot = new Vector2(0.5f, 1); rt.offsetMin = new Vector2(8, 0); rt.offsetMax = new Vector2(-8, 0);
            cnt.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize; VLG(cnt, 6, 6);
            var t = Txt("Txt", cnt.transform, f, "", 15, TextAnchor.UpperLeft, Color.white, 24); t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            sc.content = rt; sc.viewport = g.GetComponent<RectTransform>();
            return (sc, t);
        }
        private static Button Btn(string n, Transform p, Font f, string lbl, GeneratedUISprites s, Color? tint = null, float h = 40f)
        {
            var g = new GameObject(n); g.transform.SetParent(p, false); g.AddComponent<RectTransform>();
            g.AddComponent<LayoutElement>().preferredHeight = h;
            var img = g.AddComponent<Image>(); img.sprite = s.ButtonNormal; img.type = Image.Type.Sliced; img.color = tint ?? Color.white;
            var b = g.AddComponent<Button>(); b.targetGraphic = img; b.transition = Selectable.Transition.SpriteSwap;
            b.spriteState = new SpriteState { highlightedSprite = s.ButtonHover, pressedSprite = s.ButtonPressed };
            var lt = Stretch("T", g.transform, Vector2.zero, Vector2.one).AddComponent<Text>();
            lt.font = f; lt.text = lbl; lt.fontSize = 14; lt.fontStyle = FontStyle.Bold; lt.alignment = TextAnchor.MiddleCenter; lt.color = Color.white; lt.raycastTarget = false;
            return b;
        }
        private static (Button, Outline) ClassBtn(string n, Transform p, Font f, string lbl, GeneratedUISprites s)
        {
            var b = Btn(n, p, f, lbl, s, null, 46);
            var o = b.gameObject.AddComponent<Outline>(); o.effectColor = Color.yellow; o.effectDistance = new Vector2(2, -2);
            return (b, o);
        }
        private static (InputField, Outline) InputBox(string n, Transform p, Font f, string ph, Sprite bg)
        {
            var g = new GameObject(n); g.transform.SetParent(p, false); g.AddComponent<RectTransform>(); g.AddComponent<LayoutElement>().preferredHeight = 46;
            var img = g.AddComponent<Image>(); img.sprite = bg; img.type = Image.Type.Sliced;
            var o = g.AddComponent<Outline>(); o.effectColor = Color.red; o.effectDistance = new Vector2(2, -2);
            var inp = g.AddComponent<InputField>();
            var phT = Stretch("PH", g.transform, Vector2.zero, Vector2.one).AddComponent<Text>(); phT.font = f; phT.text = ph; phT.fontSize = 15; phT.alignment = TextAnchor.MiddleLeft; phT.color = new Color(0.6f, 0.65f, 0.72f); phT.GetComponent<RectTransform>().offsetMin = new Vector2(12, 0);
            var txt = Stretch("TX", g.transform, Vector2.zero, Vector2.one).AddComponent<Text>(); txt.font = f; txt.fontSize = 16; txt.fontStyle = FontStyle.Bold; txt.alignment = TextAnchor.MiddleLeft; txt.color = Color.white; txt.GetComponent<RectTransform>().offsetMin = new Vector2(12, 0);
            inp.placeholder = phT; inp.textComponent = txt;
            return (inp, o);
        }
        private static void Spacer(Transform p) { var g = new GameObject("Sp"); g.transform.SetParent(p, false); g.AddComponent<RectTransform>(); }
    }
}
#endif
