using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using MySqlConnector;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MazmorraDeSombras
{
    /// <summary>
    /// Gestor maestro asíncrono de "La Mazmorra de Sombras".
    /// Combate ACID protegido con try/catch/finally, daño enemigo en tiempo real hacia MySQL,
    /// banner cinematográfico de sala (07_Banner_Sala), narrativa progresiva rica y puntos de inspección.
    /// </summary>
    public class UnityGameManager : MonoBehaviour
    {
        [Header("Configuración MySQL")]
        public DatabaseConfig dbConfig = new DatabaseConfig();

        [Header("Referencias de Escena")]
        [SerializeField] private PlayerController3D playerController;
        [SerializeField] private NetworkLootManager lootManager;
        [SerializeField] private MenuPreviewController menuPreviewController;
        [SerializeField] private EnemyEntity[] enemigosEnEscena;
        [SerializeField] private DoorTrigger puertaTesoreria;

        [Header("01_HUD_Jugador")]
        [SerializeField] private Text txtCabeceraHeroe;
        [SerializeField] private Slider sliderHP;
        [SerializeField] private Text txtHP;
        [SerializeField] private Slider sliderMP;
        [SerializeField] private Text txtMP;
        [SerializeField] private Slider sliderXP;
        [SerializeField] private Text txtRecursos;

        [Header("03_Consola_Narrativa")]
        [SerializeField] private Text txtConsolaNarrativa;
        [SerializeField] private ScrollRect scrollConsola;

        [Header("04_Panel_Acciones")]
        [SerializeField] private Button btnNorte;
        [SerializeField] private Button btnSur;
        [SerializeField] private Button btnEste;
        [SerializeField] private Button btnOeste;
        [SerializeField] private Button btnMirar;
        [SerializeField] private Button btnAtacar;
        [SerializeField] private Button btnGuardarNube;

        [Header("05_Modal_Login, Banners y 07_Banner_Sala")]
        [SerializeField] private GameObject panelModalLogin;
        [SerializeField] private InputField inputNickname;
        [SerializeField] private Button btnEntrarMazmorra;
        [SerializeField] private Text txtEstadoLogin;
        [SerializeField] private GameObject bannerInteraccion;
        [SerializeField] private Text txtBannerInteraccion;
        [SerializeField] private CanvasGroup bannerSalaGroup;
        [SerializeField] private Text txtBannerSalaTitulo;
        [SerializeField] private Text txtBannerSalaSubtitulo;

        [Header("Combate y Cloud Save")]
        [SerializeField] private float intervaloCloudSaveSeg = 8f;
        [SerializeField] private float radioDeteccionTarget = 8.0f;
        [SerializeField] private float cooldownAtaqueSeg = 0.6f;

        private int _idJugador = -1;
        private int _idPersonaje = -1;
        private int _salaActualId = 1;
        private bool _sesionIniciada = false;
        private bool _estaAtacando = false;
        private float _ultimoAtaqueTime = -10f;

        private EnemyEntity _enemigoObjetivoActual;
        private DoorTrigger _puertaActiva;
        private RoomInspectionTrigger _inspeccionActiva;
        private Coroutine _corrutinaBannerTemporal;
        private Coroutine _corrutinaBannerSala;

        public bool SesionIniciada => _sesionIniciada;

        public bool PuedeEnemigoActuar(int salaEnemigo)
        {
            if (!_sesionIniciada || salaEnemigo != _salaActualId) return false;
            if (lootManager != null && lootManager.InventarioAbierto) return false;
            return true;
        }

        private static readonly Dictionary<int, Vector3> CentrosSalas = new Dictionary<int, Vector3>
        {
            { 1, new Vector3(0f, 0.1f, 0f) },
            { 2, new Vector3(0f, 0.1f, 16f) },
            { 3, new Vector3(16f, 0.1f, 16f) },
            { 4, new Vector3(-16f, 0.1f, 16f) },
            { 5, new Vector3(-16f, 0.1f, 32f) },
            { 6, new Vector3(-16f, 0.1f, 48f) }
        };

        private static readonly Dictionary<int, (string subtitulo, string salidas)> NarrativaSalas = new Dictionary<int, (string, string)>
        {
            { 1, ("Santuario de Fuego Eterno • Zona Segura (+5 HP/MP)", "Al Norte se abre el arco hacia el Corredor de los Susurros.") },
            { 2, ("Donde los ecos metálicos anuncian peligro...", "Salidas: Sur (Vestíbulo), Este (Armería Olvidada), Oeste (Cámara de Alquimia).") },
            { 3, ("Forja abandonada y hierro oxidado", "Salida: Oeste hacia el Corredor de los Susurros.") },
            { 4, ("Vapores arcanos y frascos incandescentes", "Salidas: Este (Corredor de los Susurros), Norte (Antecámara Real).") },
            { 5, ("El umbral del Guardián Maldito", "Salidas: Sur (Cámara de Alquimia), Norte (Puerta Sellada de la Tesorería Real).") },
            { 6, ("La cámara dorada de las reliquias eternas", "Salida: Sur hacia la Antecámara Real.") }
        };

        private void Awake()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (lootManager != null) lootManager.dbConfig = dbConfig;
            EnlazarBotonesEnTiempoDeEjecucion();
        }

        private void EnlazarBotonesEnTiempoDeEjecucion()
        {
            BindButton(btnEntrarMazmorra, "EntrarMazmorra", () => _ = IniciarSesionOCrearHeroeAsync());
            BindButton(btnNorte, "Norte", () => _ = MoverJugadorAsync("NORTE"));
            BindButton(btnSur, "Sur", () => _ = MoverJugadorAsync("SUR"));
            BindButton(btnEste, "Este", () => _ = MoverJugadorAsync("ESTE"));
            BindButton(btnOeste, "Oeste", () => _ = MoverJugadorAsync("OESTE"));
            BindButton(btnMirar, "Mirar", () => _ = RefrescarEstadoCompletoAsync(true));
            BindButton(btnAtacar, "Atacar", () => _ = AtacarEnemigoEnSalaActualAsync());
            BindButton(btnGuardarNube, "GuardarNube", () => _ = SincronizarCloudSaveAsync());
        }

        private void BindButton(Button btn, string nombre, UnityEngine.Events.UnityAction accion)
        {
            if (btn == null) return;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() =>
            {
                Debug.Log($"[HUD] Botón pulsado: {nombre}");
                accion.Invoke();
            });
        }

        private void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (panelModalLogin != null) panelModalLogin.SetActive(true);
            if (bannerInteraccion != null) bannerInteraccion.SetActive(false);
            if (bannerSalaGroup != null) bannerSalaGroup.alpha = 0f;
            if (playerController != null) playerController.SetControlHabilitado(false);

            AgregarLogNarrativo("<color=#E6C15A>Bienvenido a La Mazmorra de Sombras.</color> Forja tu héroe para comenzar.");
            StartCoroutine(CorrutinaAutoCloudSave());
            _ = VerificarEstadoMySQLAsync();
        }

        private void Update()
        {
            if (!_sesionIniciada || playerController == null) return;
            ActualizarEnemigoObjetivo();
        }

        private void ActualizarEnemigoObjetivo()
        {
            EnemyEntity mejor = BuscarEnemigoMasCercanoEnSala();
            if (_enemigoObjetivoActual != mejor)
            {
                if (_enemigoObjetivoActual != null) _enemigoObjetivoActual.SetTargeted(false);
                _enemigoObjetivoActual = mejor;
                if (_enemigoObjetivoActual != null) _enemigoObjetivoActual.SetTargeted(true);
            }
        }

        private EnemyEntity BuscarEnemigoMasCercanoEnSala()
        {
            if (enemigosEnEscena == null || playerController == null) return null;
            EnemyEntity mejor = null;
            float menorDist = float.MaxValue;
            Vector3 posJugador = playerController.transform.position;

            foreach (var e in enemigosEnEscena)
            {
                if (e == null || !e.EstaVivo) continue;
                float dist = Vector3.Distance(posJugador, e.transform.position);
                if (e.salaId == _salaActualId && (dist <= radioDeteccionTarget || dist < menorDist))
                {
                    if (dist < menorDist)
                    {
                        menorDist = dist;
                        mejor = e;
                    }
                }
            }
            return mejor;
        }

        public void RegistrarPuertaActiva(DoorTrigger puerta, string mensaje)
        {
            _puertaActiva = puerta;
            MostrarBanner(mensaje, 0f);
        }

        public void LimpiarPuertaActiva(DoorTrigger puerta)
        {
            if (_puertaActiva == puerta)
            {
                _puertaActiva = null;
                if (_inspeccionActiva == null && bannerInteraccion != null)
                    bannerInteraccion.SetActive(false);
            }
        }

        public void RegistrarInspeccionActiva(RoomInspectionTrigger insp, string mensaje)
        {
            _inspeccionActiva = insp;
            MostrarBanner(mensaje, 0f);
        }

        public void LimpiarInspeccionActiva(RoomInspectionTrigger insp)
        {
            if (_inspeccionActiva == insp)
            {
                _inspeccionActiva = null;
                if (_puertaActiva == null && bannerInteraccion != null)
                    bannerInteraccion.SetActive(false);
            }
        }

        public void EjecutarInteraccionE()
        {
            if (!_sesionIniciada) return;
            if (_puertaActiva != null && _puertaActiva.EstaJugadorEnZona)
            {
                _ = MoverJugadorAsync(_puertaActiva.direccion);
            }
            else if (_inspeccionActiva != null && _inspeccionActiva.EstaJugadorEnZona)
            {
                AgregarLogNarrativo($"<color=#67E8F9>[EXAMINAR: {_inspeccionActiva.nombreObjeto}]</color> {_inspeccionActiva.textoNarrativo}");
            }
            else
            {
                _ = AtacarEnemigoEnSalaActualAsync();
            }
        }

        private void MostrarBanner(string texto, float duracionSeg)
        {
            if (bannerInteraccion == null || txtBannerInteraccion == null) return;
            if (_corrutinaBannerTemporal != null) StopCoroutine(_corrutinaBannerTemporal);

            txtBannerInteraccion.text = texto;
            bannerInteraccion.SetActive(true);

            if (duracionSeg > 0f)
                _corrutinaBannerTemporal = StartCoroutine(OcultarBannerDespues(duracionSeg));
        }

        private IEnumerator OcultarBannerDespues(float seg)
        {
            yield return new WaitForSeconds(seg);
            if (_puertaActiva == null && _inspeccionActiva == null && bannerInteraccion != null)
                bannerInteraccion.SetActive(false);
        }

        private void MostrarBannerCinematograficoSala(string nombreSala, string subtitulo)
        {
            if (bannerSalaGroup == null || txtBannerSalaTitulo == null) return;
            if (_corrutinaBannerSala != null) StopCoroutine(_corrutinaBannerSala);
            _corrutinaBannerSala = StartCoroutine(CorrutinaBannerSala(nombreSala, subtitulo));
        }

        private IEnumerator CorrutinaBannerSala(string titulo, string subtitulo)
        {
            txtBannerSalaTitulo.text = titulo.ToUpperInvariant();
            if (txtBannerSalaSubtitulo != null) txtBannerSalaSubtitulo.text = subtitulo;

            float t = 0f;
            while (t < 0.5f) { t += Time.deltaTime; bannerSalaGroup.alpha = t / 0.5f; yield return null; }
            bannerSalaGroup.alpha = 1f;
            yield return new WaitForSeconds(2.5f);
            t = 0f;
            while (t < 0.5f) { t += Time.deltaTime; bannerSalaGroup.alpha = 1f - (t / 0.5f); yield return null; }
            bannerSalaGroup.alpha = 0f;
        }

        private async Task VerificarEstadoMySQLAsync()
        {
            try
            {
                await using var conn = new MySqlConnection(dbConfig.BuildConnectionString());
                await conn.OpenAsync();
                if (menuPreviewController != null)
                    menuPreviewController.SetEstadoConexionMySQL(true, "MySQL 8.0 Conectado");
            }
            catch
            {
                if (menuPreviewController != null)
                    menuPreviewController.SetEstadoConexionMySQL(false, "MySQL Desconectado");
            }
        }

        private IEnumerator CorrutinaAutoCloudSave()
        {
            var espera = new WaitForSeconds(intervaloCloudSaveSeg);
            while (true)
            {
                yield return espera;
                if (_sesionIniciada && _idPersonaje > 0)
                    _ = SincronizarCloudSaveAsync(silencioso: true);
            }
        }

        public async Task IniciarSesionOCrearHeroeAsync()
        {
            string nick = inputNickname != null ? inputNickname.text.Trim() : "Heroe";
            if (string.IsNullOrEmpty(nick) || nick.Length < 3)
            {
                MostrarEstadoLogin("Escribe un nickname de al menos 3 caracteres.");
                if (menuPreviewController != null) menuPreviewController.MarcarNicknameError();
                return;
            }

            string clase = menuPreviewController != null ? menuPreviewController.ClaseSeleccionada : "GUERRERO";
            MostrarEstadoLogin("Conectando con la Mazmorra...");

            try
            {
                await using var conn = new MySqlConnection(dbConfig.BuildConnectionString());
                await conn.OpenAsync();

                if (menuPreviewController != null)
                    menuPreviewController.SetEstadoConexionMySQL(true, "MySQL 8.0 Conectado");

                await using var cmd = new MySqlCommand("sp_crear_jugador", conn) { CommandType = CommandType.StoredProcedure };
                cmd.Parameters.AddWithValue("p_nickname", nick);
                cmd.Parameters.AddWithValue("p_clase", clase);
                var outStatus = new MySqlParameter("p_status", MySqlDbType.VarChar, 100) { Direction = ParameterDirection.Output };
                cmd.Parameters.Add(outStatus);

                await cmd.ExecuteNonQueryAsync();
                string status = outStatus.Value?.ToString() ?? "ERROR";

                if (status == "ERROR_NICKNAME_DUPLICADO")
                {
                    MostrarEstadoLogin($"El nickname '{nick}' ya existe. Elige otro nombre.");
                    if (menuPreviewController != null) menuPreviewController.MarcarNicknameError();
                    return;
                }
                if (status != "SUCCESS")
                {
                    MostrarEstadoLogin($"Error al crear personaje: {status}");
                    return;
                }

                await using var cmdId = new MySqlCommand(
                    "SELECT j.id_jugador, pu.id_personaje FROM jugadores_rpg j INNER JOIN personajes_unity pu ON pu.id_jugador = j.id_jugador WHERE j.nickname = @nick LIMIT 1;", conn);
                cmdId.Parameters.AddWithValue("@nick", nick);

                await using var reader = await cmdId.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                {
                    _idJugador = reader.GetInt32("id_jugador");
                    _idPersonaje = reader.GetInt32("id_personaje");
                }

                _sesionIniciada = true;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;

                if (playerController != null)
                {
                    playerController.ConfigurarClaseVisual(clase);
                    playerController.SetControlHabilitado(true);
                }

                if (menuPreviewController != null)
                    menuPreviewController.IniciarTransicionAlJuego();
                else if (panelModalLogin != null)
                    panelModalLogin.SetActive(false);

                AgregarLogNarrativo($"<color=#6EE787>¡Héroe {nick} ({clase}) forjado con éxito!</color>");
                await RefrescarEstadoCompletoAsync(true);
            }
            catch (Exception ex)
            {
                if (menuPreviewController != null)
                    menuPreviewController.SetEstadoConexionMySQL(false, "MySQL Desconectado");
                MostrarEstadoLogin("No se pudo conectar a MySQL. Verifica que el servidor esté encendido.");
                Debug.LogError($"[UnityGameManager] Error de conexión MySQL: {ex.Message}");
            }
        }

        public async Task MoverJugadorAsync(string direccion)
        {
            if (!_sesionIniciada) return;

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
                string resultado = outRes.Value?.ToString() ?? string.Empty;

                if (resultado.Contains("Tesorería Real") && !resultado.Contains("ACCESO DENEGADO") && puertaTesoreria != null)
                    puertaTesoreria.AbrirPuertaConAnimacion();

                if (resultado.Contains("ACCESO DENEGADO") || resultado.Contains("bloquea"))
                {
                    AgregarLogNarrativo($"<color=#F87171>[{direccion}]</color> {resultado}");
                    MostrarBanner(resultado, 3.5f);
                }

                await RefrescarEstadoCompletoAsync(false);
            }
            catch (Exception ex)
            {
                AgregarLogNarrativo($"<color=#F87171>Error al moverse: {ex.Message}</color>");
            }
        }

        public async Task AtacarEnemigoEnSalaActualAsync()
        {
            if (!_sesionIniciada || _estaAtacando) return;
            if (Time.time - _ultimoAtaqueTime < cooldownAtaqueSeg) return;

            EnemyEntity objetivo = _enemigoObjetivoActual != null && _enemigoObjetivoActual.EstaVivo
                ? _enemigoObjetivoActual
                : BuscarEnemigoMasCercanoEnSala();

            if (objetivo == null || !objetivo.EstaVivo)
            {
                AgregarLogNarrativo("<color=#FBBF24>No hay enemigos vivos en esta sala.</color>");
                return;
            }

            _estaAtacando = true;
            _ultimoAtaqueTime = Time.time;
            if (btnAtacar != null) btnAtacar.interactable = false;

            try
            {
                if (playerController != null)
                {
                    playerController.MirarHacia(objetivo.transform.position);
                    playerController.TriggerAttackAnimation();
                }

                await using var conn = new MySqlConnection(dbConfig.BuildConnectionString());
                await conn.OpenAsync();

                await using var cmd = new MySqlCommand("sp_atacar", conn) { CommandType = CommandType.StoredProcedure };
                cmd.Parameters.AddWithValue("p_id_jugador", _idJugador);
                cmd.Parameters.AddWithValue("p_id_enemigo", objetivo.idEnemigo);
                var outLog = new MySqlParameter("p_log_combate", MySqlDbType.Text) { Direction = ParameterDirection.Output };
                cmd.Parameters.Add(outLog);

                await cmd.ExecuteNonQueryAsync();
                string logCombate = outLog.Value?.ToString() ?? string.Empty;

                AgregarLogNarrativo($"<color=#F87171>[COMBATE]</color> {logCombate}");

                bool esCritico = logCombate.Contains("CRÍTICO");
                int dano = ExtraerDanoDelLog(logCombate);
                if (dano > 0) objetivo.MostrarFeedbackImpacto(dano, esCritico);

                if (logCombate.Contains("HAS CAÍDO"))
                    MostrarBanner("<color=#F87171><b>HAS CAÍDO</b> — Respawn en Vestíbulo (-20% Oro)</color>", 4.0f);

                if (logCombate.Contains("derrotaste") && lootManager != null && _idPersonaje > 0)
                {
                    string loot = await lootManager.GenerarLootProceduralAsync(_idPersonaje);
                    AgregarLogNarrativo($"<color=#6EE787>[BOTÍN]</color> Obtuviste: <b>{loot}</b>");
                }

                await RefrescarEstadoCompletoAsync(false);
            }
            catch (Exception ex)
            {
                AgregarLogNarrativo($"<color=#F87171>Error en combate: {ex.Message}</color>");
                Debug.LogError($"[UnityGameManager] Error en AtacarEnemigoEnSalaActualAsync: {ex.Message}");
            }
            finally
            {
                _estaAtacando = false;
                if (btnAtacar != null) btnAtacar.interactable = true;
            }
        }

        /// <summary>
        /// Invocado por la IA enemiga al golpear al jugador en tiempo real.
        /// Descuenta HP en MySQL para activar tg_muerte_jugador si llega a 0.
        /// </summary>
        public async Task RecibirDanoEnemigoAsync(string nombreEnemigo, int dano)
        {
            if (!_sesionIniciada || _idJugador <= 0) return;

            if (playerController != null)
                FloatingDamageText.Spawn(playerController.transform.position + Vector3.up * 2.2f, $"-{dano}", false);

            AgregarLogNarrativo($"<color=#F87171>[ATAQUE ENEMIGO]</color> <b>{nombreEnemigo}</b> te golpea causando <b>-{dano} HP</b>.");

            try
            {
                int salaAntes = _salaActualId;
                await using var conn = new MySqlConnection(dbConfig.BuildConnectionString());
                await conn.OpenAsync();

                const string sql = "UPDATE jugadores_rpg SET puntos_vida = GREATEST(0, puntos_vida - @dano) WHERE id_jugador = @id;";
                await using var cmd = new MySqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@dano", dano);
                cmd.Parameters.AddWithValue("@id", _idJugador);
                await cmd.ExecuteNonQueryAsync();

                await RefrescarEstadoCompletoAsync(false);

                // Si tg_muerte_jugador transportó al jugador de vuelta a Sala 1
                if (salaAntes != 1 && _salaActualId == 1)
                {
                    MostrarBanner("<color=#F87171><b>HAS CAÍDO</b> — Respawn en Vestíbulo (-20% Oro)</color>", 4.0f);
                    AgregarLogNarrativo("<color=#F87171><b>¡HAS CAÍDO!</b></color> El santuario te ha devuelto al Vestíbulo de la Antorcha (-20% Oro).");
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[UnityGameManager] Error al aplicar daño enemigo: {ex.Message}");
            }
        }

        private int ExtraerDanoDelLog(string log)
        {
            var m = Regex.Match(log, @"(?:Infligiste\s+|-)(\d+)");
            if (m.Success && int.TryParse(m.Groups[1].Value, out int val)) return val;
            return 15;
        }

        public async Task SincronizarCloudSaveAsync(bool silencioso = false)
        {
            if (!_sesionIniciada || _idPersonaje <= 0 || playerController == null) return;

            Vector3 pos = playerController.transform.position;
            string escena = SceneManager.GetActiveScene().name;
            string jsonMisiones = $"{{\"sala_actual\":{_salaActualId}}}";
            string jsonHabilidades = "[\"Ataque_Basico\",\"Golpe_Critico\"]";
            string xStr = pos.x.ToString("F2", CultureInfo.InvariantCulture);
            string yStr = pos.y.ToString("F2", CultureInfo.InvariantCulture);
            string zStr = pos.z.ToString("F2", CultureInfo.InvariantCulture);
            string jsonAtributos = $"{{\"x\":{xStr},\"y\":{yStr},\"z\":{zStr}}}";

            try
            {
                await using var conn = new MySqlConnection(dbConfig.BuildConnectionString());
                await conn.OpenAsync();

                await using var cmd = new MySqlCommand("sp_unity_sincronizar_posicion_cloudsave", conn) { CommandType = CommandType.StoredProcedure };
                cmd.Parameters.AddWithValue("p_id_personaje", _idPersonaje);
                cmd.Parameters.AddWithValue("p_pos_x", pos.x);
                cmd.Parameters.AddWithValue("p_pos_y", pos.y);
                cmd.Parameters.AddWithValue("p_pos_z", pos.z);
                cmd.Parameters.AddWithValue("p_escena", escena);
                cmd.Parameters.AddWithValue("p_misiones", jsonMisiones);
                cmd.Parameters.AddWithValue("p_habilidades", jsonHabilidades);
                cmd.Parameters.AddWithValue("p_atributos", jsonAtributos);
                cmd.Parameters.AddWithValue("p_ip", "127.0.0.1");

                var outStatus = new MySqlParameter("p_status", MySqlDbType.VarChar, 50) { Direction = ParameterDirection.Output };
                cmd.Parameters.Add(outStatus);

                await cmd.ExecuteNonQueryAsync();
                string status = outStatus.Value?.ToString() ?? "ERROR";

                if (!silencioso || status == "BLOCKED_ANTICHEAT_SPEEDHACK")
                    AgregarLogNarrativo($"<color=#A78BFA>[CLOUD SAVE]</color> Estado: {status}");
            }
            catch (Exception ex)
            {
                if (!silencioso) AgregarLogNarrativo($"<color=#F87171>Error Cloud Save: {ex.Message}</color>");
            }
        }

        public async Task RefrescarEstadoCompletoAsync(bool forzarNarracionSala)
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
                string salaNombre = "";
                string salaDesc = "";
                int oroActual = 0;

                if (await reader.ReadAsync())
                {
                    string nick = reader.GetString("nickname");
                    string clase = reader.GetString("clase");
                    int nivel = reader.GetInt32("nivel");
                    int hp = reader.GetInt32("puntos_vida");
                    int hpMax = reader.GetInt32("puntos_vida_max");
                    int mp = reader.GetInt32("puntos_mana");
                    int mpMax = reader.GetInt32("puntos_mana_max");
                    oroActual = reader.GetInt32("oro");
                    int exp = reader.GetInt32("experiencia");
                    int nuevaSala = reader.GetInt32("id_sala");
                    salaNombre = reader.GetString("sala_nombre");
                    salaDesc = reader.GetString("sala_descripcion");

                    if (txtCabeceraHeroe != null) txtCabeceraHeroe.text = $"{nick}  |  {clase}  |  Nv. {nivel}";
                    if (sliderHP != null) { sliderHP.maxValue = hpMax; sliderHP.value = hp; }
                    if (txtHP != null) txtHP.text = $"HP: {hp} / {hpMax}";
                    if (sliderMP != null) { sliderMP.maxValue = mpMax; sliderMP.value = mp; }
                    if (txtMP != null) txtMP.text = $"MP: {mp} / {mpMax}";
                    if (sliderXP != null) { sliderXP.maxValue = nivel * 100; sliderXP.value = exp % (nivel * 100); }
                    if (txtRecursos != null) txtRecursos.text = $"Oro: {oroActual}   |   EXP: {exp}   |   Sala {nuevaSala}: {salaNombre}";

                    if (lootManager != null) lootManager.ConfigurarJugador(_idJugador, oroActual);

                    if (nuevaSala != _salaActualId)
                    {
                        cambioSala = true;
                        _salaActualId = nuevaSala;
                        if (playerController != null && CentrosSalas.TryGetValue(_salaActualId, out Vector3 centro))
                            playerController.TeletransportarASala(centro);
                    }
                }

                // Saltar ResultSet 2 (Inventario se carga en el modal dedicado)
                await reader.NextResultAsync();

                // ResultSet 3: Enemigos vivos en la sala actual
                var enemigosVivosSala = new Dictionary<int, (string nombre, int hp, int hpMax)>();
                if (await reader.NextResultAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        int idEnem = reader.GetInt32("id_enemigo");
                        string nomE = reader.GetString("nombre");
                        int hpE = reader.GetInt32("puntos_vida");
                        int hpMaxE = reader.GetInt32("puntos_vida_max");
                        enemigosVivosSala[idEnem] = (nomE, hpE, hpMaxE);
                    }
                }

                if (enemigosEnEscena != null)
                {
                    foreach (var entidad in enemigosEnEscena)
                    {
                        if (entidad == null) continue;
                        if (entidad.salaId == _salaActualId)
                        {
                            if (enemigosVivosSala.TryGetValue(entidad.idEnemigo, out var datos))
                                entidad.SincronizarSalud(datos.hp, datos.hpMax);
                            else
                                entidad.SincronizarSalud(0, entidad.puntosVidaMax);
                        }
                    }
                }

                // Narrativa progresiva rica al cambiar de sala o pulsar Mirar
                if (cambioSala || forzarNarracionSala)
                {
                    string sub = NarrativaSalas.TryGetValue(_salaActualId, out var info) ? info.subtitulo : "Explorando la Mazmorra";
                    string salidas = NarrativaSalas.TryGetValue(_salaActualId, out var info2) ? info2.salidas : "";
                    MostrarBannerCinematograficoSala(salaNombre, sub);

                    AgregarLogNarrativo($"<b><color=#E6C15A>═══ {salaNombre.ToUpperInvariant()} ═══</color></b>");
                    AgregarLogNarrativo($"<color=#67E8F9>{salaDesc}</color>");

                    if (enemigosVivosSala.Count > 0)
                    {
                        foreach (var kv in enemigosVivosSala)
                            AgregarLogNarrativo($"<color=#F87171>⚠ Amenaza presente:</color> <b>{kv.Value.nombre}</b> ({kv.Value.hp}/{kv.Value.hpMax} HP) acecha en la sala.");
                    }
                    else
                    {
                        AgregarLogNarrativo("<color=#6EE787>✔ La zona está despejada de enemigos.</color>");
                    }

                    if (!string.IsNullOrEmpty(salidas))
                        AgregarLogNarrativo($"<color=#FCD34D>➤ {salidas}</color>");
                }

                // ResultSet 4: Top 5 Leaderboard
                var topRank = new List<string>();
                if (await reader.NextResultAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        string nombreP = reader.GetString("nombre_personaje");
                        int score = reader.GetInt32("puntuacion_maxima");
                        topRank.Add($"{nombreP} — <color=#E6C15A>{score} pts</color>");
                    }
                }

                if (lootManager != null) lootManager.ActualizarRankingDesdeEstado(topRank);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[UnityGameManager] Error al refrescar estado: {ex.Message}");
            }
        }

        private void MostrarEstadoLogin(string mensaje)
        {
            if (txtEstadoLogin != null) txtEstadoLogin.text = mensaje;
        }

        public void AgregarLogNarrativo(string linea)
        {
            if (txtConsolaNarrativa == null) return;
            if (!string.IsNullOrEmpty(txtConsolaNarrativa.text))
                txtConsolaNarrativa.text += "\n";

            txtConsolaNarrativa.text += linea;

            if (scrollConsola != null)
            {
                Canvas.ForceUpdateCanvases();
                scrollConsola.verticalNormalizedPosition = 0f;
            }
        }
    }
}
