using System;
using System.Collections.Generic;
using System.Data;
using System.Text;
using System.Threading.Tasks;
using MySqlConnector;
using UnityEngine;
using UnityEngine.UI;

namespace MazmorraDeSombras
{
    public struct InventarioItemUI
    {
        public int IdObjeto;
        public string Nombre;
        public string Tipo;
        public int EfectoValor;
        public string Descripcion;
        public int Cantidad;
        public bool Equipado;
    }

    /// <summary>
    /// Gestiona la Ventana Modal Centrada de Inventario (06_Ventana_Inventario) con botones Usar/Equipar
    /// conectados a MySQL, el Loot Procedural y el Top 5 Leaderboard.
    /// </summary>
    public class NetworkLootManager : MonoBehaviour
    {
        [Header("Conexión MySQL")]
        public DatabaseConfig dbConfig = new DatabaseConfig();

        [Header("Referencias")]
        [SerializeField] private UnityGameManager gameManager;
        [SerializeField] private PlayerController3D playerController;

        [Header("Panel Lateral Derecho (Ranking + Botón Inventario)")]
        [SerializeField] private Text txtContenidoLateral;
        [SerializeField] private Button btnAbrirInventarioHUD;
        [SerializeField] private Button btnTabRanking;

        [Header("06_Ventana_Inventario (Modal Centrado 760x520)")]
        [SerializeField] private GameObject ventanaInventarioModal;
        [SerializeField] private Button btnFondoCerrarInventario;
        [SerializeField] private Button btnCerrarInventarioX;
        [SerializeField] private Text txtOroInventario;
        [SerializeField] private Transform contenedorFilasInventario;

        private readonly List<string> _cacheRanking = new List<string>();
        private readonly List<InventarioItemUI> _cacheItems = new List<InventarioItemUI>();
        private int _idJugadorActual = -1;
        private int _oroActual = 0;

        public bool InventarioAbierto => ventanaInventarioModal != null && ventanaInventarioModal.activeSelf;

        private void Awake()
        {
            if (btnAbrirInventarioHUD != null)
            {
                btnAbrirInventarioHUD.onClick.RemoveAllListeners();
                btnAbrirInventarioHUD.onClick.AddListener(ToggleVentanaInventario);
            }
            if (btnTabRanking != null)
            {
                btnTabRanking.onClick.RemoveAllListeners();
                btnTabRanking.onClick.AddListener(RenderizarRankingLateral);
            }
            if (btnCerrarInventarioX != null)
            {
                btnCerrarInventarioX.onClick.RemoveAllListeners();
                btnCerrarInventarioX.onClick.AddListener(CerrarVentanaInventario);
            }
            if (btnFondoCerrarInventario != null)
            {
                btnFondoCerrarInventario.onClick.RemoveAllListeners();
                btnFondoCerrarInventario.onClick.AddListener(CerrarVentanaInventario);
            }
        }

        private void Start()
        {
            if (ventanaInventarioModal != null)
                ventanaInventarioModal.SetActive(false);
        }

        private void Update()
        {
            if (gameManager == null || !gameManager.SesionIniciada) return;

            if (Input.GetKeyDown(KeyCode.I))
                ToggleVentanaInventario();
            else if (InventarioAbierto && Input.GetKeyDown(KeyCode.Escape))
                CerrarVentanaInventario();
        }

        public void ConfigurarJugador(int idJugador, int oro)
        {
            _idJugadorActual = idJugador;
            _oroActual = oro;
            if (txtOroInventario != null) txtOroInventario.text = $"Oro: {_oroActual}";
        }

        public void ToggleVentanaInventario()
        {
            if (InventarioAbierto) CerrarVentanaInventario();
            else _ = AbrirVentanaInventarioAsync();
        }

        public async Task AbrirVentanaInventarioAsync()
        {
            if (ventanaInventarioModal == null) return;
            ventanaInventarioModal.SetActive(true);
            if (playerController != null) playerController.SetControlHabilitado(false);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            await CargarInventarioDesdeMySQLAsync();
        }

        public void CerrarVentanaInventario()
        {
            if (ventanaInventarioModal != null) ventanaInventarioModal.SetActive(false);
            if (playerController != null && gameManager != null && gameManager.SesionIniciada)
                playerController.SetControlHabilitado(true);
        }

        public void ActualizarRankingDesdeEstado(List<string> topRanking)
        {
            _cacheRanking.Clear();
            _cacheRanking.AddRange(topRanking);
            RenderizarRankingLateral();
        }

        public void RenderizarRankingLateral()
        {
            if (txtContenidoLateral == null) return;
            var sb = new StringBuilder();
            sb.AppendLine("<b><color=#E6C15A>=== TOP 5 RANKING ===</color></b>\n");
            if (_cacheRanking.Count == 0)
                sb.AppendLine("<color=#A0A8B8>Sin registros todavía.</color>");
            else
                for (int i = 0; i < _cacheRanking.Count; i++)
                    sb.AppendLine($"<b>#{i + 1}</b> {_cacheRanking[i]}");

            sb.AppendLine("\n<color=#94A3B8>Pulsa <b>[I]</b> para abrir tu Inventario completo.</color>");
            txtContenidoLateral.text = sb.ToString();
        }

        public async Task CargarInventarioDesdeMySQLAsync()
        {
            if (_idJugadorActual <= 0) return;

            _cacheItems.Clear();
            const string sql = @"
                SELECT c.id_objeto, c.nombre, c.tipo, c.efecto_valor, c.descripcion, i.cantidad, i.equipado
                FROM inventario_jugador i
                INNER JOIN catalogo_objetos c ON i.id_objeto = c.id_objeto
                WHERE i.id_jugador = @id AND i.cantidad > 0
                ORDER BY (c.id_objeto = 4) DESC, c.tipo, c.nombre;";

            try
            {
                await using var conn = new MySqlConnection(dbConfig.BuildConnectionString());
                await conn.OpenAsync();
                await using var cmd = new MySqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@id", _idJugadorActual);

                await using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    _cacheItems.Add(new InventarioItemUI
                    {
                        IdObjeto = reader.GetInt32("id_objeto"),
                        Nombre = reader.GetString("nombre"),
                        Tipo = reader.GetString("tipo"),
                        EfectoValor = reader.GetInt32("efecto_valor"),
                        Descripcion = reader.GetString("descripcion"),
                        Cantidad = reader.GetInt32("cantidad"),
                        Equipado = reader.GetBoolean("equipado")
                    });
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[NetworkLootManager] Error cargando inventario: {ex.Message}");
            }

            ConstruirFilasUI();
        }

        private void ConstruirFilasUI()
        {
            if (contenedorFilasInventario == null) return;
            for (int i = contenedorFilasInventario.childCount - 1; i >= 0; i--)
                Destroy(contenedorFilasInventario.GetChild(i).gameObject);

            if (txtOroInventario != null) txtOroInventario.text = $"Oro: {_oroActual}";
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            if (_cacheItems.Count == 0)
            {
                var emptyGO = new GameObject("Vacio");
                emptyGO.transform.SetParent(contenedorFilasInventario, false);
                var le = emptyGO.AddComponent<LayoutElement>();
                le.preferredHeight = 48;
                var txt = emptyGO.AddComponent<Text>();
                txt.font = font; txt.fontSize = 17; txt.alignment = TextAnchor.MiddleCenter;
                txt.color = new Color(0.75f, 0.78f, 0.85f);
                txt.text = "Tu inventario está vacío. Derrota enemigos para conseguir botín.";
                txt.raycastTarget = false;
                return;
            }

            foreach (var item in _cacheItems)
            {
                var row = new GameObject($"Item_{item.IdObjeto}");
                row.transform.SetParent(contenedorFilasInventario, false);
                var rowLE = row.AddComponent<LayoutElement>();
                rowLE.preferredHeight = 72; rowLE.minHeight = 68;
                var rowBg = row.AddComponent<Image>();
                rowBg.color = new Color(0.08f, 0.10f, 0.15f, 0.94f);
                rowBg.raycastTarget = false;

                var hlg = row.AddComponent<HorizontalLayoutGroup>();
                hlg.padding = new RectOffset(12, 12, 8, 8);
                hlg.spacing = 12f;
                hlg.childAlignment = TextAnchor.MiddleLeft;
                hlg.childControlWidth = true; hlg.childControlHeight = true;
                hlg.childForceExpandWidth = false; hlg.childForceExpandHeight = false;

                // Etiqueta de tipo con color
                var badgeGO = new GameObject("TipoBadge");
                badgeGO.transform.SetParent(row.transform, false);
                var bLE = badgeGO.AddComponent<LayoutElement>();
                bLE.minWidth = 96; bLE.preferredWidth = 96; bLE.preferredHeight = 32;
                var bImg = badgeGO.AddComponent<Image>();
                bImg.color = ColorPorTipo(item.Tipo);
                bImg.raycastTarget = false;

                var bTxtGO = new GameObject("Txt");
                bTxtGO.transform.SetParent(badgeGO.transform, false);
                var btRt = bTxtGO.AddComponent<RectTransform>();
                btRt.anchorMin = Vector2.zero; btRt.anchorMax = Vector2.one;
                btRt.offsetMin = Vector2.zero; btRt.offsetMax = Vector2.zero;
                var bTxt = bTxtGO.AddComponent<Text>();
                bTxt.font = font; bTxt.fontSize = 13; bTxt.fontStyle = FontStyle.Bold;
                bTxt.alignment = TextAnchor.MiddleCenter; bTxt.color = Color.white;
                bTxt.text = item.Tipo; bTxt.raycastTarget = false;

                // Información del objeto
                var infoGO = new GameObject("Info");
                infoGO.transform.SetParent(row.transform, false);
                var infoLE = infoGO.AddComponent<LayoutElement>();
                infoLE.flexibleWidth = 1f; infoLE.preferredHeight = 56;
                var infoTxt = infoGO.AddComponent<Text>();
                infoTxt.font = font; infoTxt.fontSize = 15; infoTxt.supportRichText = true;
                infoTxt.alignment = TextAnchor.MiddleLeft; infoTxt.color = Color.white;
                infoTxt.raycastTarget = false;
                string eqTag = item.Equipado ? " <color=#6EE787>[EQUIPADO]</color>" : "";
                string efecto = item.Tipo == "POCION" ? $"+{item.EfectoValor} HP/MP" : (item.EfectoValor > 0 ? $"+{item.EfectoValor} Poder" : "Llave especial");
                infoTxt.text = $"<b>{item.Nombre}</b> <color=#E6C15A>x{item.Cantidad}</color>{eqTag}\n<color=#B0B8C8>{efecto} — {item.Descripcion}</color>";

                // Botón Usar / Equipar (excepto LLAVE)
                if (item.Tipo == "POCION" || item.Tipo == "ARMA" || item.Tipo == "ARMADURA")
                {
                    var btnGO = new GameObject("Btn_Accion");
                    btnGO.transform.SetParent(row.transform, false);
                    var btnLE = btnGO.AddComponent<LayoutElement>();
                    btnLE.minWidth = 104; btnLE.preferredWidth = 104; btnLE.preferredHeight = 40;
                    var btnImg = btnGO.AddComponent<Image>();
                    btnImg.color = item.Tipo == "POCION" ? new Color(0.16f, 0.56f, 0.28f) : new Color(0.24f, 0.38f, 0.68f);
                    var btn = btnGO.AddComponent<Button>();
                    btn.targetGraphic = btnImg;

                    var lbGO = new GameObject("Label");
                    lbGO.transform.SetParent(btnGO.transform, false);
                    var lRt = lbGO.AddComponent<RectTransform>();
                    lRt.anchorMin = Vector2.zero; lRt.anchorMax = Vector2.one;
                    lRt.offsetMin = Vector2.zero; lRt.offsetMax = Vector2.zero;
                    var lb = lbGO.AddComponent<Text>();
                    lb.font = font; lb.fontSize = 14; lb.fontStyle = FontStyle.Bold;
                    lb.alignment = TextAnchor.MiddleCenter; lb.color = Color.white;
                    lb.text = item.Tipo == "POCION" ? "Usar" : (item.Equipado ? "Equipado" : "Equipar");
                    lb.raycastTarget = false;

                    var captured = item;
                    btn.interactable = !(captured.Tipo != "POCION" && captured.Equipado);
                    btn.onClick.AddListener(() => _ = EjecutarAccionItemAsync(captured));
                }
            }
        }

        private Color ColorPorTipo(string tipo)
        {
            switch (tipo)
            {
                case "POCION": return new Color(0.16f, 0.62f, 0.30f);
                case "ARMA": return new Color(0.76f, 0.20f, 0.20f);
                case "ARMADURA": return new Color(0.20f, 0.44f, 0.80f);
                case "LLAVE": return new Color(0.84f, 0.66f, 0.14f);
                default: return new Color(0.35f, 0.38f, 0.45f);
            }
        }

        private async Task EjecutarAccionItemAsync(InventarioItemUI item)
        {
            if (_idJugadorActual <= 0) return;

            try
            {
                await using var conn = new MySqlConnection(dbConfig.BuildConnectionString());
                await conn.OpenAsync();

                if (item.Tipo == "POCION")
                {
                    bool esMana = item.Nombre.ToLowerInvariant().Contains("maná") || item.Nombre.ToLowerInvariant().Contains("mana");
                    string healSql = esMana
                        ? "UPDATE jugadores_rpg SET puntos_mana = LEAST(puntos_mana + @val, puntos_mana_max) WHERE id_jugador = @id;"
                        : "UPDATE jugadores_rpg SET puntos_vida = LEAST(puntos_vida + @val, puntos_vida_max) WHERE id_jugador = @id;";

                    await using (var cmdHeal = new MySqlCommand(healSql, conn))
                    {
                        cmdHeal.Parameters.AddWithValue("@val", item.EfectoValor);
                        cmdHeal.Parameters.AddWithValue("@id", _idJugadorActual);
                        await cmdHeal.ExecuteNonQueryAsync();
                    }

                    string decSql = item.Cantidad > 1
                        ? "UPDATE inventario_jugador SET cantidad = cantidad - 1 WHERE id_jugador = @id AND id_objeto = @obj;"
                        : "DELETE FROM inventario_jugador WHERE id_jugador = @id AND id_objeto = @obj;";

                    await using (var cmdDec = new MySqlCommand(decSql, conn))
                    {
                        cmdDec.Parameters.AddWithValue("@id", _idJugadorActual);
                        cmdDec.Parameters.AddWithValue("@obj", item.IdObjeto);
                        await cmdDec.ExecuteNonQueryAsync();
                    }

                    if (gameManager != null)
                        gameManager.AgregarLogNarrativo($"<color=#6EE787>[CURACIÓN]</color> Usaste <b>{item.Nombre}</b> (+{item.EfectoValor} {(esMana ? "MP" : "HP")}).");
                }
                else
                {
                    const string equipSql = "UPDATE inventario_jugador SET equipado = TRUE WHERE id_jugador = @id AND id_objeto = @obj;";
                    await using var cmdEq = new MySqlCommand(equipSql, conn);
                    cmdEq.Parameters.AddWithValue("@id", _idJugadorActual);
                    cmdEq.Parameters.AddWithValue("@obj", item.IdObjeto);
                    await cmdEq.ExecuteNonQueryAsync();

                    if (gameManager != null)
                        gameManager.AgregarLogNarrativo($"<color=#60A5FA>[EQUIPO]</color> Equipaste <b>{item.Nombre}</b>.");
                }

                await CargarInventarioDesdeMySQLAsync();
                if (gameManager != null) await gameManager.RefrescarEstadoCompletoAsync(false);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[NetworkLootManager] Error al usar/equipar ítem: {ex.Message}");
            }
        }

        public async Task<string> GenerarLootProceduralAsync(int idPersonaje)
        {
            try
            {
                await using var conn = new MySqlConnection(dbConfig.BuildConnectionString());
                await conn.OpenAsync();

                await using var cmd = new MySqlCommand("sp_unity_generar_loot_enemigo", conn)
                {
                    CommandType = CommandType.StoredProcedure
                };
                cmd.Parameters.AddWithValue("p_id_personaje", idPersonaje);

                var outItem = new MySqlParameter("p_item_obtenido", MySqlDbType.VarChar, 100)
                {
                    Direction = ParameterDirection.Output
                };
                cmd.Parameters.Add(outItem);

                await cmd.ExecuteNonQueryAsync();
                return outItem.Value?.ToString() ?? "Sin botín";
            }
            catch (Exception ex)
            {
                Debug.LogError($"[NetworkLootManager] Error en GenerarLootProceduralAsync: {ex.Message}");
                return "Error al generar loot";
            }
        }
    }
}
