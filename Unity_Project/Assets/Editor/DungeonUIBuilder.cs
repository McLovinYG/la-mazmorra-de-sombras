#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MazmorraDeSombras.EditorTools
{
    public struct DungeonUIReferences
    {
        public CanvasGroup HudContainerGroup;

        public Text TxtCabeceraHeroe;
        public Slider SliderHP;
        public Text TxtHP;
        public Slider SliderMP;
        public Text TxtMP;
        public Slider SliderXP;
        public Text TxtRecursos;

        public Text TxtContenidoLateral;
        public Button BtnTabInventario;
        public Button BtnTabRanking;

        public Text TxtConsolaNarrativa;
        public ScrollRect ScrollConsola;

        public Button BtnNorte;
        public Button BtnSur;
        public Button BtnEste;
        public Button BtnOeste;
        public Button BtnMirar;
        public Button BtnAtacar;
        public Button BtnGuardarNube;

        // Modal Login AAA (Alineación estricta con LayoutGroups + LayoutElement)
        public GameObject PanelModalLogin;
        public CanvasGroup ModalLoginGroup;
        public InputField InputNickname;
        public Outline NicknameOutline;
        public Button BtnClaseGuerrero;
        public Button BtnClaseMago;
        public Button BtnClasePicaro;
        public Outline OutlineGuerrero;
        public Outline OutlineMago;
        public Outline OutlinePicaro;
        public Outline FocusOutlineClases;
        public Outline FocusOutlineEntrar;
        public Text TxtPlacaClaseDerecha;
        public Slider StatHP;
        public Slider StatMP;
        public Slider StatFuerza;
        public Slider StatInteligencia;
        public Slider StatAgilidad;
        public Text TxtDescripcionClase;
        public Button BtnEntrarMazmorra;
        public Text TxtEstadoLogin;
        public Image IconoEstadoMySQL;
        public Text TxtEstadoMySQL;
        public GameObject BannerInteraccion;
        public Text TxtBannerInteraccion;

        // 06_Ventana_Inventario (Modal Centrado 760x520)
        public GameObject VentanaInventarioModal;
        public Button BtnFondoCerrarInventario;
        public Button BtnCerrarInventarioX;
        public Text TxtOroInventario;
        public Transform ContenedorFilasInventario;

        // 07_Banner_Sala (Banner Cinematográfico de Sala)
        public CanvasGroup BannerSalaGroup;
        public Text TxtBannerSalaTitulo;
        public Text TxtBannerSalaSubtitulo;
    }

    /// <summary>
    /// Constructor de UI nítida (pixelPerfect + 9-Slice sin mipmaps) y alineación estricta
    /// mediante VerticalLayoutGroup, HorizontalLayoutGroup y LayoutElement sin solapamientos.
    /// </summary>
    public static class DungeonUIBuilder
    {
        private static readonly Color ColOro = new Color(0.88f, 0.72f, 0.28f, 1f);
        private static readonly Color ColHP = new Color(0.80f, 0.19f, 0.19f, 1f);
        private static readonly Color ColMP = new Color(0.17f, 0.45f, 0.88f, 1f);
        private static readonly Color ColXP = new Color(0.56f, 0.30f, 0.88f, 1f);
        private static readonly Color ColFUE = new Color(0.90f, 0.46f, 0.16f, 1f);
        private static readonly Color ColINT = new Color(0.32f, 0.72f, 0.96f, 1f);
        private static readonly Color ColAGI = new Color(0.24f, 0.82f, 0.48f, 1f);
        private static readonly Color ColTexto = new Color(0.95f, 0.95f, 0.97f, 1f);

        private static Font DefaultFont => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        public static DungeonUIReferences BuildUI(GeneratedUISprites sprites)
        {
            var refs = new DungeonUIReferences();

            if (Resources.Load("TMP Settings") == null)
            {
                Debug.Log("[DungeonUIBuilder] TMP Essential Resources no instalados; activando Canvas.pixelPerfect = true y fuentes de alta nitidez.");
            }

            if (Object.FindFirstObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
                es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
                es.AddComponent<StandaloneInputModule>();
#endif
            }

            var canvasGO = new GameObject("Canvas_Mazmorra");
            var canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = true;
            canvas.sortingOrder = 10;

            var scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasGO.AddComponent<GraphicRaycaster>();
            Transform root = canvasGO.transform;

            // =========================================================================
            // HUD DE JUEGO (Contenedor con CanvasGroup + LayoutGroups estrictos)
            // =========================================================================
            var hudContainer = CreateStretchContainer("HUD_Container", root, Vector2.zero, Vector2.one);
            refs.HudContainerGroup = hudContainer.AddComponent<CanvasGroup>();

            // Banner superior central de interacción / muerte (no bloquea clics)
            var banner = CreateSlicedPanelAnchored("Banner_Interaccion", hudContainer.transform, sprites.PanelDark, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -110), new Vector2(580, 50));
            ConfigureVLG(banner, 10, 0);
            refs.TxtBannerInteraccion = CreateTextLE("Txt_BannerInteraccion", banner.transform, "", 16, TextAnchor.MiddleCenter, ColOro, 28, true);
            refs.BannerInteraccion = banner;
            banner.SetActive(false);

            // 07_Banner_Sala (Banner Cinematográfico de Zona)
            var bannerSala = CreateSlicedPanelAnchored("07_Banner_Sala", hudContainer.transform, sprites.PanelDark, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -22), new Vector2(620, 82));
            ConfigureVLG(bannerSala, 10, 4);
            refs.BannerSalaGroup = bannerSala.AddComponent<CanvasGroup>();
            refs.BannerSalaGroup.alpha = 0f;
            refs.BannerSalaGroup.interactable = false;
            refs.BannerSalaGroup.blocksRaycasts = false;
            refs.TxtBannerSalaTitulo = CreateTextLE("Txt_SalaTitulo", bannerSala.transform, "VESTÍBULO DE LA ANTORCHA", 24, TextAnchor.MiddleCenter, ColOro, 32, true);
            refs.TxtBannerSalaSubtitulo = CreateTextLE("Txt_SalaSubtitulo", bannerSala.transform, "Santuario de Fuego Eterno", 15, TextAnchor.MiddleCenter, ColTexto, 24);

            // 1. 01_HUD_Jugador (Top-Left)
            var hud = CreateSlicedPanelAnchored("01_HUD_Jugador", hudContainer.transform, sprites.PanelDark, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -24), new Vector2(400, 224));
            ConfigureVLG(hud, 20, 10);

            refs.TxtCabeceraHeroe = CreateTextLE("Txt_CabeceraHeroe", hud.transform, "Héroe | GUERRERO | Nv. 1", 20, TextAnchor.MiddleLeft, ColOro, 30, true);
            (refs.SliderHP, refs.TxtHP) = CreateBarLE("Barra_HP", hud.transform, ColHP, "HP: 120 / 120", 30);
            (refs.SliderMP, refs.TxtMP) = CreateBarLE("Barra_MP", hud.transform, ColMP, "MP: 30 / 30", 28);
            (refs.SliderXP, _) = CreateBarLE("Barra_XP", hud.transform, ColXP, "EXP", 18);
            refs.TxtRecursos = CreateTextLE("Txt_Recursos", hud.transform, "Oro: 50  |  EXP: 0  |  Sala 1", 15, TextAnchor.MiddleLeft, ColTexto, 26);

            // 2. 02_Panel_LateralDerecho (Top-Right)
            var lateral = CreateSlicedPanelAnchored("02_Panel_LateralDerecho", hudContainer.transform, sprites.PanelDark, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -24), new Vector2(340, 470));
            ConfigureVLG(lateral, 20, 12);

            var tabsRow = CreateHorizontalRowLE("Barra_Pestanas", lateral.transform, 42, 10);
            refs.BtnTabInventario = CreateStyledButtonLE("Btn_AbrirInventario", tabsRow.transform, "Inventario (I)", 15, sprites, new Color(0.88f, 0.72f, 0.28f), 42);
            refs.BtnTabRanking = CreateStyledButtonLE("Btn_TabRanking", tabsRow.transform, "Ranking Top 5", 15, sprites, null, 42);
            var (_, txtLat) = CreateScrollTextAreaLE("Scroll_Lateral", lateral.transform, 370, 15);
            refs.TxtContenidoLateral = txtLat;

            // 3. 03_Consola_Narrativa (Bottom-Left)
            var consola = CreateSlicedPanelAnchored("03_Consola_Narrativa", hudContainer.transform, sprites.PanelDark, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(24, 24), new Vector2(720, 240));
            ConfigureVLG(consola, 20, 10);

            CreateTextLE("Titulo_Consola", consola.transform, "CRÓNICA DE LA MAZMORRA", 16, TextAnchor.MiddleLeft, ColOro, 26, true);
            (refs.ScrollConsola, refs.TxtConsolaNarrativa) = CreateScrollTextAreaLE("Scroll_Consola", consola.transform, 162, 16);

            // 4. 04_Panel_Acciones (Bottom-Right)
            var acciones = CreateSlicedPanelAnchored("04_Panel_Acciones", hudContainer.transform, sprites.PanelDark, new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-24, 24), new Vector2(360, 250));
            ConfigureVLG(acciones, 18, 12);

            var gridGO = new GameObject("Cruceta_Direccional");
            gridGO.transform.SetParent(acciones.transform, false);
            ResetRect(gridGO);
            AddLayoutElement(gridGO, 150, 150);
            var grid = gridGO.AddComponent<GridLayoutGroup>();
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;
            grid.cellSize = new Vector2(102, 44);
            grid.spacing = new Vector2(8, 8);
            grid.childAlignment = TextAnchor.MiddleCenter;

            CreateSpacer(gridGO.transform);
            refs.BtnNorte = CreateStyledButtonLE("Btn_Norte", gridGO.transform, "Norte", 15, sprites);
            CreateSpacer(gridGO.transform);
            refs.BtnOeste = CreateStyledButtonLE("Btn_Oeste", gridGO.transform, "Oeste", 15, sprites);
            refs.BtnMirar = CreateStyledButtonLE("Btn_Mirar", gridGO.transform, "Mirar", 15, sprites);
            refs.BtnEste = CreateStyledButtonLE("Btn_Este", gridGO.transform, "Este", 15, sprites);
            CreateSpacer(gridGO.transform);
            refs.BtnSur = CreateStyledButtonLE("Btn_Sur", gridGO.transform, "Sur", 15, sprites);
            CreateSpacer(gridGO.transform);

            var bottomBtns = CreateHorizontalRowLE("Fila_Acciones", acciones.transform, 48, 10);
            refs.BtnAtacar = CreateStyledButtonLE("Btn_Atacar", bottomBtns.transform, "Atacar (E)", 15, sprites, new Color(0.86f, 0.26f, 0.26f), 48);
            refs.BtnGuardarNube = CreateStyledButtonLE("Btn_GuardarNube", bottomBtns.transform, "Guardar Nube", 15, sprites, new Color(0.28f, 0.50f, 0.86f), 48);

            // =========================================================================
            // 5. 05_Modal_Login — DISTRIBUCIÓN EN 2 MITADES LIMPIAS CON LAYOUT ESTRICTO
            // =========================================================================
            var modalRoot = CreateStretchContainer("05_Modal_Login", root, Vector2.zero, Vector2.one);
            refs.PanelModalLogin = modalRoot;
            refs.ModalLoginGroup = modalRoot.AddComponent<CanvasGroup>();

            // MITAD IZQUIERDA: anchorMin (0.04, 0.08), anchorMax (0.46, 0.92)
            var leftCard = CreateStretchContainer("Tarjeta_Izquierda_Creacion", modalRoot.transform, new Vector2(0.04f, 0.08f), new Vector2(0.46f, 0.92f));
            var lcImg = leftCard.AddComponent<Image>();
            lcImg.sprite = sprites.PanelDark;
            lcImg.type = Image.Type.Sliced;
            ConfigureVLG(leftCard, 24, 14);

            // 1) Título + Subtítulo (preferredHeight = 90)
            var titleBlock = new GameObject("Bloque_Titulo");
            titleBlock.transform.SetParent(leftCard.transform, false);
            ResetRect(titleBlock);
            AddLayoutElement(titleBlock, 90, 86);
            ConfigureVLG(titleBlock, 0, 4);

            var titulo = CreateTextLE("Txt_TituloEpico", titleBlock.transform, "LA MAZMORRA DE SOMBRAS", 34, TextAnchor.MiddleCenter, ColOro, 46, true);
            var sh = titulo.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0, 0, 0, 0.92f);
            sh.effectDistance = new Vector2(2, -2);
            CreateTextLE("Txt_Subtitulo", titleBlock.transform, "RPG Transaccional MySQL 8.0+ & Unity Engine", 16, TextAnchor.MiddleCenter, new Color(0.82f, 0.84f, 0.92f), 26);

            CreateDividerLE(leftCard.transform, sprites.DividerRunic);

            // 2) Etiqueta + InputField de Nickname (preferredHeight = 78)
            var nickBlock = new GameObject("Bloque_Nickname");
            nickBlock.transform.SetParent(leftCard.transform, false);
            ResetRect(nickBlock);
            AddLayoutElement(nickBlock, 78, 74);
            ConfigureVLG(nickBlock, 0, 6);

            CreateTextLE("Lbl_Nombre", nickBlock.transform, "NOMBRE DEL HÉROE", 14, TextAnchor.MiddleLeft, ColOro, 22, true);
            (refs.InputNickname, refs.NicknameOutline) = CreateStyledInputFieldLE("Input_Nickname", nickBlock.transform, "Escribe el nombre de tu leyenda...", sprites.InputFieldBg, 48);

            // 3) Selector de 3 Clases (preferredHeight = 56, mismo ancho los 3)
            var classRow = CreateHorizontalRowLE("Fila_Clases", leftCard.transform, 56, 12);
            refs.FocusOutlineClases = classRow.AddComponent<Outline>();
            refs.FocusOutlineClases.effectColor = ColOro;
            refs.FocusOutlineClases.effectDistance = new Vector2(2, -2);

            (refs.BtnClaseGuerrero, refs.OutlineGuerrero) = CreateClassButtonLE("Btn_Guerrero", classRow.transform, "Guerrero", sprites);
            (refs.BtnClaseMago, refs.OutlineMago) = CreateClassButtonLE("Btn_Mago", classRow.transform, "Mago", sprites);
            (refs.BtnClasePicaro, refs.OutlinePicaro) = CreateClassButtonLE("Btn_Picaro", classRow.transform, "Pícaro", sprites);

            // 4) Panel de Estadísticas (preferredHeight = 220 para barras + descripción sin apretarse)
            var statsPanel = new GameObject("Panel_Estadisticas");
            statsPanel.transform.SetParent(leftCard.transform, false);
            ResetRect(statsPanel);
            AddLayoutElement(statsPanel, 226, 200);
            statsPanel.AddComponent<Image>().color = new Color(0.04f, 0.05f, 0.08f, 0.72f);
            ConfigureVLG(statsPanel, 14, 8);

            (refs.StatHP, _) = CreateBarLE("Stat_HP", statsPanel.transform, ColHP, "Salud (HP)", 26);
            (refs.StatMP, _) = CreateBarLE("Stat_MP", statsPanel.transform, ColMP, "Maná (MP)", 26);
            (refs.StatFuerza, _) = CreateBarLE("Stat_Fuerza", statsPanel.transform, ColFUE, "Fuerza", 24);
            (refs.StatInteligencia, _) = CreateBarLE("Stat_Inteligencia", statsPanel.transform, ColINT, "Inteligencia", 24);
            (refs.StatAgilidad, _) = CreateBarLE("Stat_Agilidad", statsPanel.transform, ColAGI, "Agilidad (Crítico)", 24);
            refs.TxtDescripcionClase = CreateTextLE("Txt_DescripcionClase", statsPanel.transform, "Vanguardia acorazada con gran resistencia física.", 14, TextAnchor.MiddleLeft, ColTexto, 38);
            refs.TxtDescripcionClase.horizontalOverflow = HorizontalWrapMode.Wrap;

            // 5) Botón principal "FORJAR HÉROE Y ENTRAR" (preferredHeight = 60) + Estado
            refs.BtnEntrarMazmorra = CreateStyledButtonLE("Btn_EntrarMazmorra", leftCard.transform, "FORJAR HÉROE Y ENTRAR", 19, sprites, new Color(0.95f, 0.78f, 0.30f), 60);
            refs.FocusOutlineEntrar = refs.BtnEntrarMazmorra.gameObject.AddComponent<Outline>();
            refs.FocusOutlineEntrar.effectColor = new Color(0, 0, 0, 0);
            refs.FocusOutlineEntrar.effectDistance = new Vector2(2, -2);

            refs.TxtEstadoLogin = CreateTextLE("Txt_EstadoLogin", leftCard.transform, "", 14, TextAnchor.MiddleCenter, new Color(1f, 0.76f, 0.44f), 28);

            // 6) Barra inferior de ayuda de teclas
            CreateTextLE("Txt_AyudaTeclas", leftCard.transform, "[A/D o ←/→] Clase  •  [TAB] Cambiar campo  •  [ENTER] Entrar", 13, TextAnchor.MiddleCenter, new Color(0.84f, 0.78f, 0.56f), 28, true);

            // MITAD DERECHA: anchorMin (0.50, 0.08), anchorMax (0.96, 0.92) — Despejada para el héroe 3D
            var rightZone = CreateStretchContainer("Zona_Derecha_Pedestal", modalRoot.transform, new Vector2(0.50f, 0.08f), new Vector2(0.96f, 0.92f));

            // Badge discreto MySQL en la esquina superior derecha
            var mysqlBadge = CreateSlicedPanelAnchored("Badge_MySQL", rightZone.transform, sprites.PanelDark, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(0, 0), new Vector2(250, 44));
            var mbHlg = mysqlBadge.AddComponent<HorizontalLayoutGroup>();
            mbHlg.padding = new RectOffset(14, 14, 8, 8);
            mbHlg.spacing = 10f;
            mbHlg.childAlignment = TextAnchor.MiddleLeft;
            mbHlg.childControlWidth = true; mbHlg.childControlHeight = true;
            mbHlg.childForceExpandWidth = false; mbHlg.childForceExpandHeight = false;

            var dotGO = new GameObject("Dot_Estado");
            dotGO.transform.SetParent(mysqlBadge.transform, false);
            ResetRect(dotGO);
            var dotLE = dotGO.AddComponent<LayoutElement>();
            dotLE.minWidth = 14; dotLE.preferredWidth = 14; dotLE.minHeight = 14; dotLE.preferredHeight = 14;
            refs.IconoEstadoMySQL = dotGO.AddComponent<Image>();
            refs.IconoEstadoMySQL.color = new Color(0.95f, 0.75f, 0.2f);

            refs.TxtEstadoMySQL = CreateTextLE("Txt_EstadoMySQL", mysqlBadge.transform, "Comprobando MySQL...", 14, TextAnchor.MiddleLeft, ColTexto, 24);
            refs.TxtEstadoMySQL.GetComponent<LayoutElement>().flexibleWidth = 1f;

            // Placa limpia abajo mostrando la clase activa
            var placa = CreateSlicedPanelAnchored("Placa_ClaseActiva", rightZone.transform, sprites.PanelDark, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(460, 76));
            ConfigureVLG(placa, 12, 4);
            refs.TxtPlacaClaseDerecha = CreateTextLE("Txt_PlacaClase", placa.transform, "GUERRERO  •  VANGUARDIA ACORAZADA", 18, TextAnchor.MiddleCenter, ColOro, 28, true);
            CreateTextLE("Txt_HintRotar", placa.transform, "◄  Arrastra con el ratón para rotar al héroe  ►", 13, TextAnchor.MiddleCenter, new Color(0.80f, 0.82f, 0.88f), 20);

            // =========================================================================
            // 6. 06_Ventana_Inventario — MODAL CENTRADO 760x520 SOBRE FONDO #00000099
            // =========================================================================
            var invModal = CreateStretchContainer("06_Ventana_Inventario", root, Vector2.zero, Vector2.one);
            var invBackdropImg = invModal.AddComponent<Image>();
            invBackdropImg.color = new Color(0f, 0f, 0f, 0.60f); // #00000099
            refs.BtnFondoCerrarInventario = invModal.AddComponent<Button>();
            refs.BtnFondoCerrarInventario.transition = Selectable.Transition.None;
            refs.VentanaInventarioModal = invModal;

            var invPanel = CreateSlicedPanelAnchored("Panel_Central_Inventario", invModal.transform, sprites.PanelDark, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760, 520));
            invPanel.GetComponent<Image>().raycastTarget = true; // Absorbe clics dentro de la ventana
            ConfigureVLG(invPanel, 22, 14);

            // Cabecera: Título + Oro + Botón [X]
            var invHeader = CreateHorizontalRowLE("Cabecera_Inventario", invPanel.transform, 46, 12);
            var hdrHlg = invHeader.GetComponent<HorizontalLayoutGroup>();
            hdrHlg.childForceExpandWidth = false;

            var invTitle = CreateTextLE("Txt_TituloInventario", invHeader.transform, "INVENTARIO DEL HÉROE", 24, TextAnchor.MiddleLeft, ColOro, 42, true);
            invTitle.GetComponent<LayoutElement>().flexibleWidth = 1f;

            refs.TxtOroInventario = CreateTextLE("Txt_OroInventario", invHeader.transform, "Oro: 50", 18, TextAnchor.MiddleRight, new Color(1f, 0.85f, 0.30f), 42, true);
            var oroLE = refs.TxtOroInventario.GetComponent<LayoutElement>();
            oroLE.minWidth = 130; oroLE.preferredWidth = 130;

            refs.BtnCerrarInventarioX = CreateStyledButtonLE("Btn_CerrarX", invHeader.transform, "X", 18, sprites, new Color(0.82f, 0.22f, 0.22f), 42);
            var xLE = refs.BtnCerrarInventarioX.GetComponent<LayoutElement>();
            xLE.minWidth = 46; xLE.preferredWidth = 46;

            CreateDividerLE(invPanel.transform, sprites.DividerRunic);

            // ScrollRect para las filas dinámicas de inventario
            var invScrollGO = new GameObject("Scroll_Inventario");
            invScrollGO.transform.SetParent(invPanel.transform, false);
            ResetRect(invScrollGO);
            var invScrollLE = AddLayoutElement(invScrollGO, 380, 340);
            invScrollLE.flexibleHeight = 1f;
            invScrollGO.AddComponent<Image>().color = new Color(0.03f, 0.04f, 0.07f, 0.85f);
            invScrollGO.AddComponent<Mask>().showMaskGraphic = true;
            var invScroll = invScrollGO.AddComponent<ScrollRect>();
            invScroll.horizontal = false; invScroll.vertical = true;

            var invContent = new GameObject("Contenedor_Filas_Inventario");
            invContent.transform.SetParent(invScrollGO.transform, false);
            var icRt = invContent.AddComponent<RectTransform>();
            icRt.anchorMin = new Vector2(0, 1); icRt.anchorMax = new Vector2(1, 1);
            icRt.pivot = new Vector2(0.5f, 1);
            icRt.offsetMin = new Vector2(8, 0); icRt.offsetMax = new Vector2(-8, 0);
            icRt.localScale = Vector3.one;
            invContent.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            ConfigureVLG(invContent, 10, 10);

            invScroll.content = icRt;
            invScroll.viewport = invScrollGO.GetComponent<RectTransform>();
            refs.ContenedorFilasInventario = invContent.transform;
            invModal.SetActive(false);

            // Reconstrucción inmediata de todos los Layouts en el Editor
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(leftCard.GetComponent<RectTransform>());
            LayoutRebuilder.ForceRebuildLayoutImmediate(rightZone.GetComponent<RectTransform>());
            LayoutRebuilder.ForceRebuildLayoutImmediate(hud.GetComponent<RectTransform>());
            LayoutRebuilder.ForceRebuildLayoutImmediate(lateral.GetComponent<RectTransform>());
            LayoutRebuilder.ForceRebuildLayoutImmediate(consola.GetComponent<RectTransform>());
            LayoutRebuilder.ForceRebuildLayoutImmediate(acciones.GetComponent<RectTransform>());
            LayoutRebuilder.ForceRebuildLayoutImmediate(invPanel.GetComponent<RectTransform>());

            return refs;
        }

        private static void ConfigureVLG(GameObject go, int pad, float spacing)
        {
            var vlg = go.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(pad, pad, pad, pad);
            vlg.spacing = spacing;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
        }

        private static LayoutElement AddLayoutElement(GameObject go, float preferredHeight, float minHeight)
        {
            var le = go.AddComponent<LayoutElement>();
            le.preferredHeight = preferredHeight;
            le.minHeight = minHeight;
            return le;
        }

        private static void ResetRect(GameObject go)
        {
            var rt = go.GetComponent<RectTransform>();
            if (rt == null) rt = go.AddComponent<RectTransform>();
            rt.localScale = Vector3.one;
            rt.anchoredPosition = Vector2.zero;
        }

        private static GameObject CreateStretchContainer(string name, Transform parent, Vector2 aMin, Vector2 aMax)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = aMin; rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            rt.localScale = Vector3.one;
            return go;
        }

        private static GameObject CreateSlicedPanelAnchored(string name, Transform parent, Sprite sprite, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = pivot;
            rt.anchoredPosition = new Vector2(Mathf.Round(pos.x), Mathf.Round(pos.y));
            rt.sizeDelta = new Vector2(Mathf.Round(size.x), Mathf.Round(size.y));
            rt.localScale = Vector3.one;
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.raycastTarget = false;
            return go;
        }

        private static GameObject CreateHorizontalRowLE(string name, Transform parent, float height, float spacing)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            ResetRect(go);
            AddLayoutElement(go, height, height - 4f);
            var hlg = go.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = spacing;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;
            return go;
        }

        private static void CreateDividerLE(Transform parent, Sprite dividerSprite)
        {
            var go = new GameObject("Separador_Runico");
            go.transform.SetParent(parent, false);
            ResetRect(go);
            AddLayoutElement(go, 12, 10);
            var img = go.AddComponent<Image>();
            img.sprite = dividerSprite;
            img.raycastTarget = false;
        }

        private static Text CreateTextLE(string name, Transform parent, string content, int size, TextAnchor align, Color col, float height, bool bold = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            ResetRect(go);
            AddLayoutElement(go, height, height - 4f);
            var txt = go.AddComponent<Text>();
            txt.font = DefaultFont;
            txt.text = content;
            txt.fontSize = size;
            txt.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            txt.alignment = align;
            txt.color = col;
            txt.supportRichText = true;
            txt.raycastTarget = false;
            return txt;
        }

        private static (Slider, Text) CreateBarLE(string name, Transform parent, Color fillCol, string label, float height)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            ResetRect(go);
            AddLayoutElement(go, height, height - 2f);
            var bgImg = go.AddComponent<Image>();
            bgImg.color = new Color(0.05f, 0.05f, 0.08f, 0.96f);
            bgImg.raycastTarget = false;

            var slider = go.AddComponent<Slider>();
            slider.interactable = false;
            slider.minValue = 0; slider.maxValue = 100; slider.value = 100;

            var fa = CreateStretchContainer("FillArea", go.transform, Vector2.zero, Vector2.one);
            var faRt = fa.GetComponent<RectTransform>();
            faRt.offsetMin = new Vector2(2, 2); faRt.offsetMax = new Vector2(-2, -2);

            var fill = CreateStretchContainer("Fill", fa.transform, Vector2.zero, Vector2.one);
            var fillImg = fill.AddComponent<Image>();
            fillImg.color = fillCol;
            fillImg.raycastTarget = false;
            slider.fillRect = fill.GetComponent<RectTransform>();

            var txtGO = CreateStretchContainer("Label", go.transform, Vector2.zero, Vector2.one);
            var txt = txtGO.AddComponent<Text>();
            txt.font = DefaultFont;
            txt.text = label;
            txt.fontSize = 14;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = Color.white;
            txt.raycastTarget = false;
            return (slider, txt);
        }

        private static (ScrollRect, Text) CreateScrollTextAreaLE(string name, Transform parent, float height, int fontSize)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            ResetRect(go);
            var le = AddLayoutElement(go, height, height - 20f);
            le.flexibleHeight = 1f;
            go.AddComponent<Image>().color = new Color(0.03f, 0.04f, 0.07f, 0.90f);
            go.AddComponent<Mask>().showMaskGraphic = true;

            var scroll = go.AddComponent<ScrollRect>();
            scroll.horizontal = false; scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;

            var content = new GameObject("Content");
            content.transform.SetParent(go.transform, false);
            var cRt = content.AddComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0, 1); cRt.anchorMax = new Vector2(1, 1);
            cRt.pivot = new Vector2(0.5f, 1);
            cRt.offsetMin = new Vector2(8, 0); cRt.offsetMax = new Vector2(-8, 0);
            cRt.localScale = Vector3.one;
            content.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            ConfigureVLG(content, 8, 4);

            var txt = CreateTextLE("Txt_Content", content.transform, "", fontSize, TextAnchor.UpperLeft, ColTexto, 24);
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            scroll.content = cRt; scroll.viewport = go.GetComponent<RectTransform>();
            return (scroll, txt);
        }

        private static Button CreateStyledButtonLE(string name, Transform parent, string label, int fontSize, GeneratedUISprites sprites, Color? tint = null, float height = 44f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            ResetRect(go);
            AddLayoutElement(go, height, height - 4f);

            var img = go.AddComponent<Image>();
            img.sprite = sprites.ButtonNormal;
            img.type = Image.Type.Sliced;
            img.color = tint ?? Color.white;

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.transition = Selectable.Transition.SpriteSwap;
            btn.spriteState = new SpriteState
            {
                highlightedSprite = sprites.ButtonHover,
                pressedSprite = sprites.ButtonPressed,
                selectedSprite = sprites.ButtonHover
            };

            var txtGO = CreateStretchContainer("Text", go.transform, Vector2.zero, Vector2.one);
            var txt = txtGO.AddComponent<Text>();
            txt.font = DefaultFont;
            txt.text = label;
            txt.fontSize = fontSize;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = Color.white;
            txt.raycastTarget = false;
            return btn;
        }

        private static (Button, Outline) CreateClassButtonLE(string name, Transform parent, string label, GeneratedUISprites sprites)
        {
            var btn = CreateStyledButtonLE(name, parent, label, 16, sprites, null, 54f);
            btn.GetComponent<LayoutElement>().flexibleWidth = 1f;
            var outline = btn.gameObject.AddComponent<Outline>();
            outline.effectColor = ColOro;
            outline.effectDistance = new Vector2(2f, -2f);
            return (btn, outline);
        }

        private static (InputField, Outline) CreateStyledInputFieldLE(string name, Transform parent, string placeholder, Sprite bgSprite, float height)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            ResetRect(go);
            AddLayoutElement(go, height, height - 2f);

            var img = go.AddComponent<Image>();
            img.sprite = bgSprite;
            img.type = Image.Type.Sliced;

            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0.86f, 0.24f, 0.24f, 1f);
            outline.effectDistance = new Vector2(2f, -2f);

            var input = go.AddComponent<InputField>();

            var phGO = CreateStretchContainer("Placeholder", go.transform, Vector2.zero, Vector2.one);
            var phRt = phGO.GetComponent<RectTransform>();
            phRt.offsetMin = new Vector2(14, 0); phRt.offsetMax = new Vector2(-14, 0);
            var ph = phGO.AddComponent<Text>();
            ph.font = DefaultFont; ph.text = placeholder; ph.fontSize = 16;
            ph.alignment = TextAnchor.MiddleLeft; ph.color = new Color(0.62f, 0.64f, 0.72f, 0.85f);

            var txtGO = CreateStretchContainer("Text", go.transform, Vector2.zero, Vector2.one);
            var tRt = txtGO.GetComponent<RectTransform>();
            tRt.offsetMin = new Vector2(14, 0); tRt.offsetMax = new Vector2(-14, 0);
            var txt = txtGO.AddComponent<Text>();
            txt.font = DefaultFont; txt.text = ""; txt.fontSize = 17; txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleLeft; txt.color = Color.white;

            input.textComponent = txt;
            input.placeholder = ph;
            return (input, outline);
        }

        private static void CreateSpacer(Transform parent)
        {
            var go = new GameObject("Spacer");
            go.transform.SetParent(parent, false);
            ResetRect(go);
        }
    }
}
#endif
