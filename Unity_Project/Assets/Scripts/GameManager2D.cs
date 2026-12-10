using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using MySqlConnector;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MazmorraDeSombras
{
    /// <summary>
    /// Orquestador maestro del RPG 2D Top-Down "La Mazmorra de Sombras".
    /// Conecta física 2D, combate infalible con OverlapCircleAll, IA enemiga, cofres, mercader,
    /// misiones, minimapa de 8 salas, inventario central, menú con teclado y MySQL 8.0+ ACID.
    /// </summary>
    public class GameManager2D : MonoBehaviour
    {
        [Header("Configuración MySQL")]
        public DatabaseConfig dbConfig = new DatabaseConfig();

        [Header("Referencias de Escena 2D")]
        [SerializeField] private PlayerController2D playerController;
        [SerializeField] private CameraFollow2D cameraFollow;
        [SerializeField] private EnemyAI2D[] enemigosEnEscena;
        [SerializeField] private RoomDoor2D puertaTesoreria;
        [SerializeField] private Sprite fxSwordSlash;
        [SerializeField] private Sprite fxMagicBolt;

        [Header("Menú de Entrada 2D")]
        [SerializeField] private GameObject panelModalLogin;
        [SerializeField] private CanvasGroup hudContainerGroup;
        [SerializeField] private InputField inputNickname;
        [SerializeField] private Outline nicknameOutline;
        [SerializeField] private Button btnClaseGuerrero;
        [SerializeField] private Button btnClaseMago;
        [SerializeField] private Button btnClasePicaro;
        [SerializeField] private Outline outlineGuerrero;
        [SerializeField] private Outline outlineMago;
        [SerializeField] private Outline outlinePicaro;
        [SerializeField] private Image imgPreviewHeroe2D;
        [SerializeField] private Sprite sprHeroeGuerrero;
        [SerializeField] private Sprite sprHeroeMago;
        [SerializeField] private Sprite sprHeroePicaro;
        [SerializeField] private Slider statHP;
        [SerializeField] private Slider statMP;
        [SerializeField] private Slider statFuerza;
        [SerializeField] private Slider statInt;
        [SerializeField] private Slider statAgi;
        [SerializeField] private Text txtDescClase;
        [SerializeField] private Button btnEntrarMazmorra;
        [SerializeField] private Text txtEstadoLogin;
        [SerializeField] private Image iconoEstadoMySQL;
        [SerializeField] private Text txtEstadoMySQL;

        [Header("HUD Principal y Minimapa (8 Salas)")]
        [SerializeField] private Text txtCabeceraHeroe;
        [SerializeField] private Slider sliderHP;
        [SerializeField] private Text txtHP;
        [SerializeField] private Slider sliderMP;
        [SerializeField] private Text txtMP;
        [SerializeField] private Slider sliderXP;
        [SerializeField] private Text txtRecursos;
        [SerializeField] private Image[] celdasMinimapa; // Índice 0..7 => Sala 1..8

        [Header("Consola Narrativa y Banners")]
        [SerializeField] private Text txtConsolaNarrativa;
        [SerializeField] private ScrollRect scrollConsola;
        [SerializeField] private GameObject bannerInteraccion;
        [SerializeField] private Text txtBannerInteraccion;
        [SerializeField] private CanvasGroup bannerSalaGroup;
        [SerializeField] private Text txtBannerSalaTitulo;
        [SerializeField] private Text txtBannerSalaSubtitulo;

        [Header("Botones de Acción del HUD")]
        [SerializeField] private Button btnNorte;
        [SerializeField] private Button btnSur;
        [SerializeField] private Button btnEste;
        [SerializeField] private Button btnOeste;
        [SerializeField] private Button btnMirar;
        [SerializeField] private Button btnAtacar;
        [SerializeField] private Button btnGuardarNube;
        [SerializeField] private Button btnAbrirInventario;
        [SerializeField] private Button btnAbrirMisiones;

        [Header("Modales: Inventario (760x520), Misiones y Mercader")]
        [SerializeField] private GameObject modalInventario;
        [SerializeField] private Button btnCerrarInventarioX;
        [SerializeField] private Button btnFondoCerrarInventario;
        [SerializeField] private Text txtOroInventario;
        [SerializeField] private Transform contenedorFilasInventario;

        [SerializeField] private GameObject modalMisiones;
        [SerializeField] private Button btnCerrarMisionesX;
        [SerializeField] private Text txtListaMisiones;

        [SerializeField] private GameObject modalTienda;
        [SerializeField] private Button btnCerrarTiendaX;
        [SerializeField] private Text txtOroTienda;
        [SerializeField] private Button btnComprarPocionHP;
        [SerializeField] private Button btnComprarPocionMP;
        [SerializeField] private Button btnComprarEspada;
        [SerializeField] private Text txtEstadoTienda;

        private int _idJugador = -1;
        private int _idPersonaje = -1;
        private int _salaActualId = 1;
        private int _oroActual = 50;
        private string _claseActual = "GUERRERO";
        private int _indiceClase = 0;
        private int _focoMenu = 1;
        private bool _sesionIniciada = false;
        private bool _estaAtacando = false;
        private float _ultimoAtaqueTime = -10f;

        private EnemyAI2D _objetivoActual;
        private DoorTrigger2D _puertaActiva;
        private ChestInteractable2D _cofreActivo;
        private MerchantNPC2D _mercaderActivo;
        private Coroutine _corrutinaBannerSala;

        private static readonly string[] OrdenClases = { "GUERRERO", "MAGO", "PICARO" };
        private static readonly HashSet<int> SalasSeguras = new HashSet<int> { 1, 6, 8 };

        // Centros espaciales 2D de las 8 salas (paso 16 unidades)
        public static readonly Dictionary<int, Vector2> CentrosSalas2D = new Dictionary<int, Vector2>
        {
            { 1, new Vector2(0f, 0f) },
            { 2, new Vector2(0f, 16f) },
            { 3, new Vector2(16f, 16f) },
            { 4, new Vector2(-16f, 16f) },
            { 5, new Vector2(-16f, 32f) },
            { 6, new Vector2(-16f, 48f) },
            { 7, new Vector2(32f, 16f) },
            { 8, new Vector2(-32f, 16f) }
        };

        public bool SesionIniciada => _sesionIniciada;
        public bool PuedeAtacarAhora => _sesionIniciada && !AlgunModalAbierto && !_estaAtacando && (Time.time - _ultimoAtaqueTime >= 0.45f);
        public bool AlgunModalAbierto =>
            (modalInventario != null && modalInventario.activeSelf) ||
            (modalMisiones != null && modalMisiones.activeSelf) ||
            (modalTienda != null && modalTienda.activeSelf);

        public bool PuedeEnemigoActuar(int salaEnemigo) => _sesionIniciada && !AlgunModalAbierto && salaEnemigo == _salaActualId;

        private void Awake()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            Bind(btnClaseGuerrero, () => SeleccionarClase(0));
            Bind(btnClaseMago, () => SeleccionarClase(1));
            Bind(btnClasePicaro, () => SeleccionarClase(2));
            Bind(btnEntrarMazmorra, () => _ = IniciarSesionAsync());

            Bind(btnNorte, () => _ = MoverJugadorAsync("NORTE"));
            Bind(btnSur, () => _ = MoverJugadorAsync("SUR"));
            Bind(btnEste, () => _ = MoverJugadorAsync("ESTE"));
            Bind(btnOeste, () => _ = MoverJugadorAsync("OESTE"));
            Bind(btnMirar, () => _ = RefrescarEstadoCompletoAsync(true));
            Bind(btnAtacar, () => _ = AtacarEnemigoAsync());
            Bind(btnGuardarNube, () => _ = SincronizarCloudSaveAsync(false));

            Bind(btnAbrirInventario, () => _ = ToggleInventarioAsync());
            Bind(btnCerrarInventarioX, CerrarTodosLosModales);
            Bind(btnFondoCerrarInventario, CerrarTodosLosModales);

            Bind(btnAbrirMisiones, () => _ = ToggleMisionesAsync());
            Bind(btnCerrarMisionesX, CerrarTodosLosModales);

            Bind(btnCerrarTiendaX, CerrarTodosLosModales);
            Bind(btnComprarPocionHP, () => _ = ComprarObjetoMercaderAsync(1, 20, "Poción de Salud Menor"));
            Bind(btnComprarPocionMP, () => _ = ComprarObjetoMercaderAsync(5, 25, "Elixir de Maná Arcano"));
            Bind(btnComprarEspada, () => _ = ComprarObjetoMercaderAsync(2, 60, "Espada de Acero Sombrío"));

            if (inputNickname != null)
                inputNickname.onValueChanged.AddListener(ValidarNicknameVisual);
        }

        private void Bind(Button btn, UnityEngine.Events.UnityAction act)
        {
            if (btn == null) return;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(act);
        }

        private void Start()
        {
            if (panelModalLogin != null) panelModalLogin.SetActive(true);
            if (hudContainerGroup != null) { hudContainerGroup.alpha = 0f; hudContainerGroup.interactable = false; hudContainerGroup.blocksRaycasts = false; }
            if (bannerInteraccion != null) bannerInteraccion.SetActive(false);
            if (bannerSalaGroup != null) bannerSalaGroup.alpha = 0f;
            CerrarTodosLosModales();

            SeleccionarClase(0);
            ValidarNicknameVisual("");
            StartCoroutine(AutoCloudSaveLoop());
            _ = VerificarMySQLAsync();
        }

        private void Update()
        {
            if (!_sesionIniciada)
            {
                ProcesarTecladoMenu();
                return;
            }

            if (Input.GetKeyDown(KeyCode.I)) _ = ToggleInventarioAsync();
            else if (Input.GetKeyDown(KeyCode.M)) _ = ToggleMisionesAsync();
            else if (Input.GetKeyDown(KeyCode.Escape) && AlgunModalAbierto) CerrarTodosLosModales();

            ActualizarObjetivoCercano();
        }

        private void ProcesarTecladoMenu()
        {
            bool typing = inputNickname != null && inputNickname.isFocused;
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
                _focoMenu = 1;
                return;
            }
            if (Input.GetKeyDown(KeyCode.Tab))
            {
                _focoMenu = (_focoMenu + 1) % 3;
                if (_focoMenu == 0 && inputNickname != null) { inputNickname.Select(); inputNickname.ActivateInputField(); }
                else if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
                return;
            }
            if (!typing && (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow)))
                SeleccionarClase((_indiceClase + 2) % 3);
            else if (!typing && (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow)))
                SeleccionarClase((_indiceClase + 1) % 3);
            else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
                _ = IniciarSesionAsync();
        }

        private void SeleccionarClase(int idx)
        {
            _indiceClase = Mathf.Clamp(idx, 0, 2);
            _claseActual = OrdenClases[_indiceClase];

            Color oro = new Color(1f, 0.84f, 0.28f);
            Color gris = new Color(0.3f, 0.32f, 0.4f, 0.7f);
            if (outlineGuerrero != null) outlineGuerrero.effectColor = _indiceClase == 0 ? oro : gris;
            if (outlineMago != null) outlineMago.effectColor = _indiceClase == 1 ? oro : gris;
            if (outlinePicaro != null) outlinePicaro.effectColor = _indiceClase == 2 ? oro : gris;

            if (imgPreviewHeroe2D != null)
                imgPreviewHeroe2D.sprite = _indiceClase == 1 ? sprHeroeMago : (_indiceClase == 2 ? sprHeroePicaro : sprHeroeGuerrero);

            if (_indiceClase == 1) SetMenuStats(80, 100, 8, 25, 12, "Mago: alto poder arcano y maná abundante.");
            else if (_indiceClase == 2) SetMenuStats(95, 50, 14, 12, 25, "Pícaro: golpes críticos x2 con dagas gemelas.");
            else SetMenuStats(120, 30, 20, 10, 10, "Guerrero: gran vitalidad, escudo y fuerza física.");
        }

        private void SetMenuStats(int hp, int mp, int fue, int intel, int agi, string desc)
        {
            if (statHP != null) { statHP.maxValue = 130; statHP.value = hp; }
            if (statMP != null) { statMP.maxValue = 110; statMP.value = mp; }
            if (statFuerza != null) { statFuerza.maxValue = 30; statFuerza.value = fue; }
            if (statInt != null) { statInt.maxValue = 30; statInt.value = intel; }
            if (statAgi != null) { statAgi.maxValue = 30; statAgi.value = agi; }
            if (txtDescClase != null) txtDescClase.text = desc;
        }

        private void ValidarNicknameVisual(string s)
        {
            if (nicknameOutline == null) return;
            bool ok = !string.IsNullOrWhiteSpace(s) && s.Trim().Length >= 3;
            nicknameOutline.effectColor = ok ? new Color(0.24f, 0.82f, 0.44f) : new Color(0.90f, 0.24f, 0.24f);
        }

        private async Task VerificarMySQLAsync()
        {
            try
            {
                await using var conn = new MySqlConnection(dbConfig.BuildConnectionString());
                await conn.OpenAsync();
                if (iconoEstadoMySQL != null) iconoEstadoMySQL.color = new Color(0.24f, 0.82f, 0.44f);
                if (txtEstadoMySQL != null) txtEstadoMySQL.text = "MySQL 8.0 Conectado";
            }
            catch
            {
                if (iconoEstadoMySQL != null) iconoEstadoMySQL.color = new Color(0.90f, 0.24f, 0.24f);
                if (txtEstadoMySQL != null) txtEstadoMySQL.text = "MySQL Desconectado";
            }
        }

        private async Task IniciarSesionAsync()
        {
            string nick = inputNickname != null ? inputNickname.text.Trim() : "";
            if (nick.Length < 3)
            {
                if (txtEstadoLogin != null) txtEstadoLogin.text = "<color=#F87171>Escribe un nickname de al menos 3 caracteres.</color>";
                if (inputNickname != null) { inputNickname.Select(); inputNickname.ActivateInputField(); }
                return;
            }

            if (txtEstadoLogin != null) txtEstadoLogin.text = "Conectando con MySQL...";

            try
            {
                await using var conn = new MySqlConnection(dbConfig.BuildConnectionString());
                await conn.OpenAsync();

                await using var cmd = new MySqlCommand("sp_crear_jugador", conn) { CommandType = CommandType.StoredProcedure };
                cmd.Parameters.AddWithValue("p_nickname", nick);
                cmd.Parameters.AddWithValue("p_clase", _claseActual);
                var outSt = new MySqlParameter("p_status", MySqlDbType.VarChar, 100) { Direction = ParameterDirection.Output };
                cmd.Parameters.Add(outSt);
                await cmd.ExecuteNonQueryAsync();

                string st = outSt.Value?.ToString() ?? "ERROR";
                if (st == "ERROR_NICKNAME_DUPLICADO")
                {
                    if (txtEstadoLogin != null) txtEstadoLogin.text = $"<color=#F87171>'{nick}' ya existe. Usa otro nombre.</color>";
                    return;
                }
                if (st != "SUCCESS")
                {
                    if (txtEstadoLogin != null) txtEstadoLogin.text = $"Error: {st}";
                    return;
                }

                await using (var cmdId = new MySqlCommand("SELECT j.id_jugador, pu.id_personaje FROM jugadores_rpg j INNER JOIN personajes_unity pu ON pu.id_jugador=j.id_jugador WHERE j.nickname=@n LIMIT 1;", conn))
                {
                    cmdId.Parameters.AddWithValue("@n", nick);
                    await using var r = await cmdId.ExecuteReaderAsync();
                    if (await r.ReadAsync()) { _idJugador = r.GetInt32(0); _idPersonaje = r.GetInt32(1); }
                }

                _sesionIniciada = true;
                if (panelModalLogin != null) panelModalLogin.SetActive(false);
                if (hudContainerGroup != null) { hudContainerGroup.alpha = 1f; hudContainerGroup.interactable = true; hudContainerGroup.blocksRaycasts = true; }
                if (playerController != null)
                {
                    playerController.ConfigurarClaseVisual(_claseActual);
                    playerController.TeletransportarASala(CentrosSalas2D[1]);
                    playerController.SetControlHabilitado(true);
                }

                AgregarLog($"<color=#6EE787>¡Héroe {nick} ({_claseActual}) listo para la aventura 2D!</color>");
                await RefrescarEstadoCompletoAsync(true);
            }
            catch (Exception ex)
            {
                if (txtEstadoLogin != null) txtEstadoLogin.text = "<color=#F87171>No se pudo conectar a MySQL.</color>";
                Debug.LogError($"[GameManager2D] Error login: {ex.Message}");
            }
        }

        // --- INTERACCIÓN (PUERTAS, COFRES, MERCADER) ---
        public void MostrarAvisoInteractivo(string msg) => MostrarBannerInteraccion(msg);
        public void OcultarAvisoInteractivo() => OcultarBannerSiVacio();

        public void RegistrarPuertaActiva(DoorTrigger2D d, string msg) { _puertaActiva = d; MostrarBannerInteraccion(msg); }
        public void LimpiarPuertaActiva(DoorTrigger2D d) { if (_puertaActiva == d) { _puertaActiva = null; OcultarBannerSiVacio(); } }
        public void RegistrarCofreActivo(ChestInteractable2D c, string msg) { _cofreActivo = c; MostrarBannerInteraccion(msg); }
        public void LimpiarCofreActivo(ChestInteractable2D c) { if (_cofreActivo == c) { _cofreActivo = null; OcultarBannerSiVacio(); } }
        public void RegistrarMercaderActivo(MerchantNPC2D m, string msg) { _mercaderActivo = m; MostrarBannerInteraccion(msg); }
        public void LimpiarMercaderActivo(MerchantNPC2D m) { if (_mercaderActivo == m) { _mercaderActivo = null; OcultarBannerSiVacio(); } }

        private void MostrarBannerInteraccion(string msg)
        {
            if (bannerInteraccion == null || txtBannerInteraccion == null) return;
            txtBannerInteraccion.text = msg;
            bannerInteraccion.SetActive(true);
        }

        private void OcultarBannerSiVacio()
        {
            if (_puertaActiva == null && _cofreActivo == null && _mercaderActivo == null && bannerInteraccion != null)
                bannerInteraccion.SetActive(false);
        }

        public void EjecutarInteraccionE()
        {
            if (!_sesionIniciada || AlgunModalAbierto) return;
            if (_mercaderActivo != null && _mercaderActivo.EstaJugadorCerca) { AbrirTiendaMercader(); return; }
            if (_cofreActivo != null && _cofreActivo.PuedeAbrirse) { _ = AbrirCofreAsync(_cofreActivo); return; }
        }

        private async Task AbrirCofreAsync(ChestInteractable2D cofre)
        {
            cofre.MarcarAbierto();
            try
            {
                await using var conn = new MySqlConnection(dbConfig.BuildConnectionString());
                await conn.OpenAsync();
                await using var cmd = new MySqlCommand("sp_unity_generar_loot_enemigo", conn) { CommandType = CommandType.StoredProcedure };
                cmd.Parameters.AddWithValue("p_id_personaje", _idPersonaje);
                var outItem = new MySqlParameter("p_item_obtenido", MySqlDbType.VarChar, 100) { Direction = ParameterDirection.Output };
                cmd.Parameters.Add(outItem);
                await cmd.ExecuteNonQueryAsync();
                string item = outItem.Value?.ToString() ?? "Monedas";
                AgregarLog($"<color=#6EE787>[COFRE]</color> Abriste {cofre.nombreCofre} y encontraste: <b>{item}</b>!");
                await RefrescarEstadoCompletoAsync(false);
            }
            catch (Exception ex) { Debug.LogError($"[GameManager2D] Error cofre: {ex.Message}"); }
        }

        // --- COMBATE 2D INFALIBLE (OverlapCircleAll + VFX + try/catch/finally) ---
        private void ActualizarObjetivoCercano()
        {
            if (playerController == null) return;
            EnemyAI2D mejor = null;
            float minDist = 6.5f;
            Vector2 pos = playerController.transform.position;

            if (enemigosEnEscena != null)
            {
                foreach (var e in enemigosEnEscena)
                {
                    if (e == null || !e.EstaVivo || e.salaId != _salaActualId) continue;
                    float d = Vector2.Distance(pos, e.transform.position);
                    if (d < minDist) { minDist = d; mejor = e; }
                }
            }

            if (_objetivoActual != mejor)
            {
                if (_objetivoActual != null) _objetivoActual.SetTargeted(false);
                _objetivoActual = mejor;
                if (_objetivoActual != null) _objetivoActual.SetTargeted(true);
            }
        }

        public async Task AtacarEnemigoAsync()
        {
            if (!_sesionIniciada || AlgunModalAbierto || _estaAtacando || playerController == null) return;
            if (Time.time - _ultimoAtaqueTime < 0.45f) return;

            _estaAtacando = true;
            _ultimoAtaqueTime = Time.time;
            if (btnAtacar != null) btnAtacar.interactable = false;

            try
            {
                Vector2 posJug = playerController.transform.position;
                EnemyAI2D objetivo = null;
                float mejorDist = float.MaxValue;

                // Detección infalible por OverlapCircleAll (radio 4.5f)
                Collider2D[] hits = Physics2D.OverlapCircleAll(posJug, 4.5f);
                foreach (var h in hits)
                {
                    var e = h.GetComponent<EnemyAI2D>();
                    if (e != null && e.EstaVivo && e.salaId == _salaActualId)
                    {
                        float d = Vector2.Distance(posJug, e.transform.position);
                        if (d < mejorDist) { mejorDist = d; objetivo = e; }
                    }
                }

                Vector2 dirFX = objetivo != null
                    ? ((Vector2)objetivo.transform.position - posJug).normalized
                    : playerController.UltimaDireccion;

                playerController.TriggerAttackVisual();
                SpawnAtaqueFX(posJug, dirFX, objetivo != null ? (Vector2)objetivo.transform.position : posJug + dirFX * 1.4f);

                if (objetivo == null)
                {
                    AgregarLog("<color=#FBBF24>Lanzas un golpe al aire. Acércate a un enemigo para impactar.</color>");
                    return;
                }

                await using var conn = new MySqlConnection(dbConfig.BuildConnectionString());
                await conn.OpenAsync();
                await using var cmd = new MySqlCommand("sp_atacar", conn) { CommandType = CommandType.StoredProcedure };
                cmd.Parameters.AddWithValue("p_id_jugador", _idJugador);
                cmd.Parameters.AddWithValue("p_id_enemigo", objetivo.idEnemigo);
                var outLog = new MySqlParameter("p_log_combate", MySqlDbType.Text) { Direction = ParameterDirection.Output };
                cmd.Parameters.Add(outLog);
                await cmd.ExecuteNonQueryAsync();

                string log = outLog.Value?.ToString() ?? "";
                AgregarLog($"<color=#F87171>[COMBATE]</color> {log}");

                bool crit = log.Contains("CRÍTICO");
                var m = Regex.Match(log, @"(?:Infligiste\s+|-)(\d+)");
                int dano = m.Success && int.TryParse(m.Groups[1].Value, out int v) ? v : 15;
                objetivo.RecibirImpactoVisual(posJug, dano, crit);
                if (crit && cameraFollow != null) cameraFollow.TriggerShake(0.24f, 0.20f);

                if (log.Contains("derrotaste") && _idPersonaje > 0)
                {
                    await using var cmdLoot = new MySqlCommand("sp_unity_generar_loot_enemigo", conn) { CommandType = CommandType.StoredProcedure };
                    cmdLoot.Parameters.AddWithValue("p_id_personaje", _idPersonaje);
                    var outL = new MySqlParameter("p_item_obtenido", MySqlDbType.VarChar, 100) { Direction = ParameterDirection.Output };
                    cmdLoot.Parameters.Add(outL);
                    await cmdLoot.ExecuteNonQueryAsync();
                    AgregarLog($"<color=#6EE787>[BOTÍN]</color> Obtuviste: <b>{outL.Value}</b>");
                }

                await RefrescarEstadoCompletoAsync(false);
            }
            catch (Exception ex)
            {
                AgregarLog($"<color=#F87171>Error combate: {ex.Message}</color>");
                Debug.LogError($"[GameManager2D] Error combate: {ex.Message}");
            }
            finally
            {
                _estaAtacando = false;
                if (btnAtacar != null) btnAtacar.interactable = true;
            }
        }

        private void SpawnAtaqueFX(Vector2 origen, Vector2 dir, Vector2 destino)
        {
            var go = new GameObject("FX_Ataque2D");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 15;
            bool esMago = _claseActual == "MAGO";
            sr.sprite = esMago ? fxMagicBolt : fxSwordSlash;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            go.transform.rotation = Quaternion.Euler(0, 0, angle);
            go.transform.position = origen + dir * 0.9f;
            StartCoroutine(AnimarFX(go, origen + dir * 0.6f, destino, esMago ? 0.22f : 0.16f));
        }

        private IEnumerator AnimarFX(GameObject go, Vector2 a, Vector2 b, float dur)
        {
            float t = 0f;
            while (t < dur && go != null)
            {
                t += Time.deltaTime;
                go.transform.position = Vector2.Lerp(a, b, t / dur);
                yield return null;
            }
            if (go != null) Destroy(go);
        }

        public async Task RecibirDanoEnemigoAsync(string nombreEnemigo, int dano, Vector2 direccionGolpe = default)
        {
            if (!_sesionIniciada || _idJugador <= 0) return;

            // Invulnerabilidad durante el Dash (esquiva perfecta!)
            if (playerController != null && playerController.EsInvulnerable)
            {
                FloatingDamageText.Spawn(playerController.transform.position + Vector3.up * 0.9f, "¡ESQUIVADO!", true);
                AgregarLog($"<color=#6EE787>[ESQUIVA]</color> Esquivaste el golpe de <b>{nombreEnemigo}</b> con Dash.");
                return;
            }

            if (playerController != null)
                playerController.PlayHitFeedback(direccionGolpe, dano);

            AgregarLog($"<color=#F87171>[DAÑO]</color> <b>{nombreEnemigo}</b> te golpea (-{dano} HP).");

            try
            {
                int salaAntes = _salaActualId;
                await using var conn = new MySqlConnection(dbConfig.BuildConnectionString());
                await conn.OpenAsync();
                await using var cmd = new MySqlCommand("UPDATE jugadores_rpg SET puntos_vida = GREATEST(0, puntos_vida - @d) WHERE id_jugador = @id;", conn);
                cmd.Parameters.AddWithValue("@d", dano);
                cmd.Parameters.AddWithValue("@id", _idJugador);
                await cmd.ExecuteNonQueryAsync();

                await RefrescarEstadoCompletoAsync(false);
                if (salaAntes != 1 && _salaActualId == 1)
                    AgregarLog("<color=#F87171><b>¡HAS CAÍDO!</b></color> Respawn automático en Vestíbulo (-20% oro).");
            }
            catch (Exception ex) { Debug.LogError($"[GameManager2D] Error daño enemigo: {ex.Message}"); }
        }

        // --- MOVIMIENTO POR SALAS Y NARRATIVA ---
        public async Task MoverJugadorAsync(string direccion)
        {
            if (!_sesionIniciada || AlgunModalAbierto) return;
            try
            {
                await using var conn = new MySqlConnection(dbConfig.BuildConnectionString());
                await conn.OpenAsync();
                await using var cmd = new MySqlCommand("sp_moverse", conn) { CommandType = CommandType.StoredProcedure };
                cmd.Parameters.AddWithValue("p_id_jugador", _idJugador);
                cmd.Parameters.AddWithValue("p_direccion", direccion);
                var outRes = new MySqlParameter("p_resultado", MySqlDbType.Text) { Direction = ParameterDirection.Output };
                cmd.Parameters.Add(outRes);
                await cmd.ExecuteNonQueryAsync();

                string res = outRes.Value?.ToString() ?? "";
                if (res.Contains("Tesorería Real") && !res.Contains("ACCESO DENEGADO") && puertaTesoreria != null)
                    puertaTesoreria.DesbloquearVisualmente();

                if (res.Contains("ACCESO DENEGADO") || res.Contains("bloquea"))
                    AgregarLog($"<color=#F87171>[{direccion}]</color> {res}");

                await RefrescarEstadoCompletoAsync(false);
            }
            catch (Exception ex) { AgregarLog($"<color=#F87171>Error movimiento: {ex.Message}</color>"); }
        }

        public async Task RefrescarEstadoCompletoAsync(bool forzarNarracion)
        {
            if (!_sesionIniciada || _idJugador <= 0) return;
            try
            {
                await using var conn = new MySqlConnection(dbConfig.BuildConnectionString());
                await conn.OpenAsync();
                await using var cmd = new MySqlCommand("sp_obtener_estado_completo", conn) { CommandType = CommandType.StoredProcedure };
                cmd.Parameters.AddWithValue("p_id_jugador", _idJugador);
                await using var reader = await cmd.ExecuteReaderAsync();

                bool cambioSala = false;
                string salaNombre = "", salaDesc = "";

                if (await reader.ReadAsync())
                {
                    string nick = reader.GetString("nickname");
                    string clase = reader.GetString("clase");
                    int nivel = reader.GetInt32("nivel");
                    int hp = reader.GetInt32("puntos_vida");
                    int hpMax = reader.GetInt32("puntos_vida_max");
                    int mp = reader.GetInt32("puntos_mana");
                    int mpMax = reader.GetInt32("puntos_mana_max");
                    _oroActual = reader.GetInt32("oro");
                    int exp = reader.GetInt32("experiencia");
                    int nuevaSala = reader.GetInt32("id_sala");
                    salaNombre = reader.GetString("sala_nombre");
                    salaDesc = reader.GetString("sala_descripcion");

                    if (txtCabeceraHeroe != null) txtCabeceraHeroe.text = $"{nick} | {clase} | Nv. {nivel}";
                    if (sliderHP != null) { sliderHP.maxValue = hpMax; sliderHP.value = hp; }
                    if (txtHP != null) txtHP.text = $"HP: {hp}/{hpMax}";
                    if (sliderMP != null) { sliderMP.maxValue = mpMax; sliderMP.value = mp; }
                    if (txtMP != null) txtMP.text = $"MP: {mp}/{mpMax}";
                    if (sliderXP != null) { sliderXP.maxValue = nivel * 100; sliderXP.value = exp % (nivel * 100); }
                    if (txtRecursos != null) txtRecursos.text = $"Oro: {_oroActual}  |  EXP: {exp}  |  Sala {nuevaSala}: {salaNombre}";
                    if (txtOroTienda != null) txtOroTienda.text = $"Tu Oro: {_oroActual}";
                    if (txtOroInventario != null) txtOroInventario.text = $"Oro: {_oroActual}";

                    if (nuevaSala != _salaActualId)
                    {
                        cambioSala = true;
                        _salaActualId = nuevaSala;
                        if (playerController != null && CentrosSalas2D.TryGetValue(_salaActualId, out Vector2 c))
                            playerController.TeletransportarASala(c);
                    }
                    ActualizarMinimapa();
                }

                await reader.NextResultAsync(); // Saltar inventario (se carga en modal)

                var vivos = new Dictionary<int, (string nom, int hp, int max)>();
                if (await reader.NextResultAsync())
                {
                    while (await reader.ReadAsync())
                        vivos[reader.GetInt32("id_enemigo")] = (reader.GetString("nombre"), reader.GetInt32("puntos_vida"), reader.GetInt32("puntos_vida_max"));
                }

                if (enemigosEnEscena != null)
                {
                    foreach (var e in enemigosEnEscena)
                    {
                        if (e == null || e.salaId != _salaActualId) continue;
                        if (vivos.TryGetValue(e.idEnemigo, out var d)) e.SincronizarSalud(d.hp, d.max);
                        else e.SincronizarSalud(0, e.puntosVidaMax);
                    }
                }

                if (cambioSala || forzarNarracion)
                {
                    if (bannerSalaGroup != null)
                    {
                        if (_corrutinaBannerSala != null) StopCoroutine(_corrutinaBannerSala);
                        _corrutinaBannerSala = StartCoroutine(MostrarBannerSala(salaNombre, $"Sala {_salaActualId} de 8"));
                    }
                    AgregarLog($"<b><color=#E6C15A>═══ {salaNombre.ToUpperInvariant()} ═══</color></b>");
                    AgregarLog($"<color=#67E8F9>{salaDesc}</color>");
                    if (vivos.Count > 0)
                        AgregarLog($"<color=#F87171>⚠ {vivos.Count} enemigo(s) acechan en esta zona.</color>");
                    else
                        AgregarLog("<color=#6EE787>✔ Zona despejada.</color>");
                }
            }
            catch (Exception ex) { Debug.LogError($"[GameManager2D] Error refresco: {ex.Message}"); }
        }

        private void ActualizarMinimapa()
        {
            if (celdasMinimapa == null) return;
            for (int i = 0; i < celdasMinimapa.Length; i++)
            {
                if (celdasMinimapa[i] == null) continue;
                int idSala = i + 1;
                if (idSala == _salaActualId) celdasMinimapa[i].color = new Color(0.96f, 0.78f, 0.22f, 1f); // Dorado actual
                else if (SalasSeguras.Contains(idSala)) celdasMinimapa[i].color = new Color(0.20f, 0.62f, 0.34f, 0.9f); // Verde segura
                else celdasMinimapa[i].color = new Color(0.24f, 0.26f, 0.34f, 0.85f);
            }
        }

        private IEnumerator MostrarBannerSala(string titulo, string sub)
        {
            if (txtBannerSalaTitulo != null) txtBannerSalaTitulo.text = titulo.ToUpperInvariant();
            if (txtBannerSalaSubtitulo != null) txtBannerSalaSubtitulo.text = sub;
            float t = 0f;
            while (t < 0.4f) { t += Time.deltaTime; bannerSalaGroup.alpha = t / 0.4f; yield return null; }
            bannerSalaGroup.alpha = 1f;
            yield return new WaitForSeconds(2.4f);
            t = 0f;
            while (t < 0.4f) { t += Time.deltaTime; bannerSalaGroup.alpha = 1f - (t / 0.4f); yield return null; }
            bannerSalaGroup.alpha = 0f;
        }

        // --- MODALES: INVENTARIO, MISIONES, MERCADER ---
        private void CerrarTodosLosModales()
        {
            if (modalInventario != null) modalInventario.SetActive(false);
            if (modalMisiones != null) modalMisiones.SetActive(false);
            if (modalTienda != null) modalTienda.SetActive(false);
            if (playerController != null && _sesionIniciada) playerController.SetControlHabilitado(true);
        }

        private async Task ToggleInventarioAsync()
        {
            if (modalInventario == null) return;
            if (modalInventario.activeSelf) { CerrarTodosLosModales(); return; }
            CerrarTodosLosModales();
            modalInventario.SetActive(true);
            if (playerController != null) playerController.SetControlHabilitado(false);
            await CargarInventarioModalAsync();
        }

        private async Task CargarInventarioModalAsync()
        {
            if (contenedorFilasInventario == null || _idJugador <= 0) return;
            for (int i = contenedorFilasInventario.childCount - 1; i >= 0; i--)
                Destroy(contenedorFilasInventario.GetChild(i).gameObject);

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            const string sql = "SELECT c.id_objeto, c.nombre, c.tipo, c.efecto_valor, c.descripcion, i.cantidad, i.equipado FROM inventario_jugador i INNER JOIN catalogo_objetos c ON i.id_objeto=c.id_objeto WHERE i.id_jugador=@id AND i.cantidad>0 ORDER BY (c.id_objeto=4) DESC, c.tipo;";

            try
            {
                await using var conn = new MySqlConnection(dbConfig.BuildConnectionString());
                await conn.OpenAsync();
                await using var cmd = new MySqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@id", _idJugador);
                await using var r = await cmd.ExecuteReaderAsync();
                while (await r.ReadAsync())
                {
                    int idObj = r.GetInt32(0); string nom = r.GetString(1); string tipo = r.GetString(2);
                    int val = r.GetInt32(3); string desc = r.GetString(4); int cant = r.GetInt32(5); bool eq = r.GetBoolean(6);

                    var row = new GameObject($"Row_{idObj}");
                    row.transform.SetParent(contenedorFilasInventario, false);
                    var le = row.AddComponent<LayoutElement>(); le.preferredHeight = 64; le.minHeight = 60;
                    var bg = row.AddComponent<Image>(); bg.color = new Color(0.08f, 0.10f, 0.16f, 0.95f); bg.raycastTarget = false;
                    var hlg = row.AddComponent<HorizontalLayoutGroup>();
                    hlg.padding = new RectOffset(12, 12, 6, 6); hlg.spacing = 10f;
                    hlg.childControlWidth = true; hlg.childControlHeight = true; hlg.childForceExpandWidth = false;

                    var info = new GameObject("Info"); info.transform.SetParent(row.transform, false);
                    info.AddComponent<LayoutElement>().flexibleWidth = 1f;
                    var t = info.AddComponent<Text>(); t.font = font; t.fontSize = 15; t.supportRichText = true; t.color = Color.white; t.raycastTarget = false;
                    t.text = $"<b>[{tipo}] {nom}</b> <color=#E6C15A>x{cant}</color>{(eq ? " <color=#6EE787>[EQUIPADO]</color>" : "")}\n<color=#B0B8C8>{desc}</color>";

                    if (tipo == "POCION" || tipo == "ARMA" || tipo == "ARMADURA")
                    {
                        var bGO = new GameObject("Btn"); bGO.transform.SetParent(row.transform, false);
                        var ble = bGO.AddComponent<LayoutElement>(); ble.minWidth = 96; ble.preferredWidth = 96; ble.preferredHeight = 36;
                        var bImg = bGO.AddComponent<Image>(); bImg.color = tipo == "POCION" ? new Color(0.18f, 0.58f, 0.30f) : new Color(0.24f, 0.40f, 0.72f);
                        var btn = bGO.AddComponent<Button>(); btn.targetGraphic = bImg;
                        var lt = new GameObject("Txt"); lt.transform.SetParent(bGO.transform, false);
                        var lrt = lt.AddComponent<RectTransform>(); lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one; lrt.offsetMin = Vector2.zero; lrt.offsetMax = Vector2.zero;
                        var txt = lt.AddComponent<Text>(); txt.font = font; txt.fontSize = 14; txt.fontStyle = FontStyle.Bold; txt.alignment = TextAnchor.MiddleCenter; txt.color = Color.white; txt.raycastTarget = false;
                        txt.text = tipo == "POCION" ? "Usar" : (eq ? "Equipado" : "Equipar");
                        btn.interactable = !(tipo != "POCION" && eq);
                        btn.onClick.AddListener(() => _ = UsarOEquiparItemAsync(idObj, nom, tipo, val, cant));
                    }
                }
            }
            catch (Exception ex) { Debug.LogError($"[GameManager2D] Error inventario: {ex.Message}"); }
        }

        private async Task UsarOEquiparItemAsync(int idObj, string nom, string tipo, int val, int cant)
        {
            try
            {
                await using var conn = new MySqlConnection(dbConfig.BuildConnectionString());
                await conn.OpenAsync();
                if (tipo == "POCION")
                {
                    bool mana = nom.ToLowerInvariant().Contains("maná");
                    string q = mana
                        ? "UPDATE jugadores_rpg SET puntos_mana=LEAST(puntos_mana+@v,puntos_mana_max) WHERE id_jugador=@id;"
                        : "UPDATE jugadores_rpg SET puntos_vida=LEAST(puntos_vida+@v,puntos_vida_max) WHERE id_jugador=@id;";
                    await using (var c = new MySqlCommand(q, conn)) { c.Parameters.AddWithValue("@v", val); c.Parameters.AddWithValue("@id", _idJugador); await c.ExecuteNonQueryAsync(); }
                    string d = cant > 1 ? "UPDATE inventario_jugador SET cantidad=cantidad-1 WHERE id_jugador=@id AND id_objeto=@o;" : "DELETE FROM inventario_jugador WHERE id_jugador=@id AND id_objeto=@o;";
                    await using (var c = new MySqlCommand(d, conn)) { c.Parameters.AddWithValue("@id", _idJugador); c.Parameters.AddWithValue("@o", idObj); await c.ExecuteNonQueryAsync(); }
                    AgregarLog($"<color=#6EE787>[POCIÓN]</color> Usaste {nom} (+{val}).");
                }
                else
                {
                    await using var c = new MySqlCommand("UPDATE inventario_jugador SET equipado=TRUE WHERE id_jugador=@id AND id_objeto=@o;", conn);
                    c.Parameters.AddWithValue("@id", _idJugador); c.Parameters.AddWithValue("@o", idObj); await c.ExecuteNonQueryAsync();
                    AgregarLog($"<color=#60A5FA>[EQUIPO]</color> Equipaste {nom}.");
                }
                await CargarInventarioModalAsync();
                await RefrescarEstadoCompletoAsync(false);
            }
            catch (Exception ex) { Debug.LogError($"[GameManager2D] Error usar/equipar: {ex.Message}"); }
        }

        private async Task ToggleMisionesAsync()
        {
            if (modalMisiones == null) return;
            if (modalMisiones.activeSelf) { CerrarTodosLosModales(); return; }
            CerrarTodosLosModales();
            modalMisiones.SetActive(true);
            if (playerController != null) playerController.SetControlHabilitado(false);

            var sb = new StringBuilder();
            const string sql = "SELECT m.titulo, m.descripcion, mj.progreso_actual, m.cantidad_requerida, mj.completada, m.recompensa_oro FROM misiones_jugador mj INNER JOIN misiones m ON mj.id_mision=m.id_mision WHERE mj.id_jugador=@id;";
            try
            {
                await using var conn = new MySqlConnection(dbConfig.BuildConnectionString());
                await conn.OpenAsync();
                await using var cmd = new MySqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@id", _idJugador);
                await using var r = await cmd.ExecuteReaderAsync();
                while (await r.ReadAsync())
                {
                    bool comp = r.GetBoolean(4);
                    string col = comp ? "#6EE787" : "#E6C15A";
                    sb.AppendLine($"<b><color={col}>• {r.GetString(0)} [{r.GetInt32(2)}/{r.GetInt32(3)}]</color></b> {(comp ? "(COMPLETADA)" : "")}");
                    sb.AppendLine($"  <color=#CBD5E1>{r.GetString(1)} — Recompensa: {r.GetInt32(5)} Oro</color>\n");
                }
            }
            catch (Exception ex) { sb.AppendLine($"Error: {ex.Message}"); }
            if (txtListaMisiones != null) txtListaMisiones.text = sb.ToString();
        }

        private void AbrirTiendaMercader()
        {
            if (modalTienda == null) return;
            CerrarTodosLosModales();
            modalTienda.SetActive(true);
            if (txtOroTienda != null) txtOroTienda.text = $"Tu Oro: {_oroActual}";
            if (txtEstadoTienda != null) txtEstadoTienda.text = "Elige un objeto para comprar con tu oro:";
            if (playerController != null) playerController.SetControlHabilitado(false);
        }

        private async Task ComprarObjetoMercaderAsync(int idObjeto, int precio, string nombre)
        {
            try
            {
                await using var conn = new MySqlConnection(dbConfig.BuildConnectionString());
                await conn.OpenAsync();
                await using var cmd = new MySqlCommand("sp_comprar_objeto", conn) { CommandType = CommandType.StoredProcedure };
                cmd.Parameters.AddWithValue("p_id_jugador", _idJugador);
                cmd.Parameters.AddWithValue("p_id_objeto", idObjeto);
                cmd.Parameters.AddWithValue("p_precio", precio);
                var outSt = new MySqlParameter("p_status", MySqlDbType.VarChar, 100) { Direction = ParameterDirection.Output };
                cmd.Parameters.Add(outSt);
                await cmd.ExecuteNonQueryAsync();

                string st = outSt.Value?.ToString() ?? "ERROR";
                if (st == "SUCCESS")
                {
                    if (txtEstadoTienda != null) txtEstadoTienda.text = $"<color=#6EE787>¡Compraste {nombre} por {precio} oro!</color>";
                    AgregarLog($"<color=#E6C15A>[MERCADER]</color> Compraste <b>{nombre}</b> (-{precio} oro).");
                    await RefrescarEstadoCompletoAsync(false);
                }
                else
                {
                    if (txtEstadoTienda != null) txtEstadoTienda.text = $"<color=#F87171>No se pudo comprar: {st}</color>";
                }
            }
            catch (Exception ex) { Debug.LogError($"[GameManager2D] Error tienda: {ex.Message}"); }
        }

        // --- CLOUD SAVE PERIÓDICO (posicion_z = 0) ---
        private IEnumerator AutoCloudSaveLoop()
        {
            var wait = new WaitForSeconds(8f);
            while (true) { yield return wait; if (_sesionIniciada && _idPersonaje > 0) _ = SincronizarCloudSaveAsync(true); }
        }

        public async Task SincronizarCloudSaveAsync(bool silencioso)
        {
            if (!_sesionIniciada || _idPersonaje <= 0 || playerController == null) return;
            Vector3 p = playerController.transform.position;
            string sx = p.x.ToString("F2", CultureInfo.InvariantCulture);
            string sy = p.y.ToString("F2", CultureInfo.InvariantCulture);

            try
            {
                await using var conn = new MySqlConnection(dbConfig.BuildConnectionString());
                await conn.OpenAsync();
                await using var cmd = new MySqlCommand("sp_unity_sincronizar_posicion_cloudsave", conn) { CommandType = CommandType.StoredProcedure };
                cmd.Parameters.AddWithValue("p_id_personaje", _idPersonaje);
                cmd.Parameters.AddWithValue("p_pos_x", p.x);
                cmd.Parameters.AddWithValue("p_pos_y", p.y);
                cmd.Parameters.AddWithValue("p_pos_z", 0f);
                cmd.Parameters.AddWithValue("p_escena", SceneManager.GetActiveScene().name);
                cmd.Parameters.AddWithValue("p_misiones", $"{{\"sala\":{_salaActualId}}}");
                cmd.Parameters.AddWithValue("p_habilidades", "[\"Ataque_2D\"]");
                cmd.Parameters.AddWithValue("p_atributos", $"{{\"x\":{sx},\"y\":{sy},\"z\":0}}");
                cmd.Parameters.AddWithValue("p_ip", "127.0.0.1");
                var outSt = new MySqlParameter("p_status", MySqlDbType.VarChar, 50) { Direction = ParameterDirection.Output };
                cmd.Parameters.Add(outSt);
                await cmd.ExecuteNonQueryAsync();
                if (!silencioso) AgregarLog($"<color=#A78BFA>[CLOUD SAVE 2D]</color> {outSt.Value}");
            }
            catch (Exception ex) { if (!silencioso) AgregarLog($"<color=#F87171>Error Cloud Save: {ex.Message}</color>"); }
        }

        public void AgregarLog(string msg)
        {
            if (txtConsolaNarrativa == null) return;
            if (!string.IsNullOrEmpty(txtConsolaNarrativa.text)) txtConsolaNarrativa.text += "\n";
            txtConsolaNarrativa.text += msg;
            if (scrollConsola != null) { Canvas.ForceUpdateCanvases(); scrollConsola.verticalNormalizedPosition = 0f; }
        }
    }
}
