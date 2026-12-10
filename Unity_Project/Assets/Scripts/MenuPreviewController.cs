using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MazmorraDeSombras
{
    /// <summary>
    /// Controla la pantalla de entrada AAA con pedestal 3D vivo, rotación con ratón,
    /// navegación completa por teclado (A/D, Flechas, Tab, Enter, Escape),
    /// selector visual de 3 clases con tarjeta de estadísticas en vivo y transición cinematográfica.
    /// </summary>
    public class MenuPreviewController : MonoBehaviour
    {
        [Header("Cámaras y Pedestal 3D")]
        [SerializeField] private Camera menuCamera;
        [SerializeField] private Camera mainCamera;
        [SerializeField] private Transform pedestalHeroPivot;
        [SerializeField] private GameObject previewGuerrero;
        [SerializeField] private GameObject previewMago;
        [SerializeField] private GameObject previewPicaro;
        [SerializeField] private ParticleSystem classSwitchParticles;
        [SerializeField] private float autoRotateSpeed = 18f;

        [Header("CanvasGroups de Transición")]
        [SerializeField] private CanvasGroup modalLoginGroup;
        [SerializeField] private CanvasGroup hudContainerGroup;

        [Header("Selector Visual de Clases")]
        [SerializeField] private Button btnClaseGuerrero;
        [SerializeField] private Button btnClaseMago;
        [SerializeField] private Button btnClasePicaro;
        [SerializeField] private Outline outlineGuerrero;
        [SerializeField] private Outline outlineMago;
        [SerializeField] private Outline outlinePicaro;
        [SerializeField] private Text txtPlacaClaseDerecha;

        [Header("Tarjeta de Estadísticas en Vivo")]
        [SerializeField] private Slider statHP;
        [SerializeField] private Slider statMP;
        [SerializeField] private Slider statFuerza;
        [SerializeField] private Slider statInteligencia;
        [SerializeField] private Slider statAgilidad;
        [SerializeField] private Text txtDescripcionClase;

        [Header("Navegación por Teclado y Validación")]
        [SerializeField] private InputField inputNickname;
        [SerializeField] private Outline nicknameOutline;
        [SerializeField] private Outline focusOutlineClases;
        [SerializeField] private Outline focusOutlineEntrar;
        [SerializeField] private Button btnEntrarMazmorra;
        [SerializeField] private Text txtEstadoLogin;
        [SerializeField] private Image iconoEstadoMySQL;
        [SerializeField] private Text txtEstadoMySQL;

        public string ClaseSeleccionada { get; private set; } = "GUERRERO";

        private static readonly string[] OrdenClases = { "GUERRERO", "MAGO", "PICARO" };
        private int _indiceClase = 0;
        private int _focoBloque = 1; // 0 = Nickname, 1 = Selector Clases, 2 = Botón Entrar

        private bool _enMenu = true;
        private bool _arrastrando;
        private float _ultimoMouseX;

        private static readonly Color ColOroActivo = new Color(1.0f, 0.84f, 0.30f, 1f);
        private static readonly Color ColBordeInactivo = new Color(0.28f, 0.30f, 0.38f, 0.75f);
        private static readonly Color ColFocoTransparente = new Color(0f, 0f, 0f, 0f);
        private static readonly Color ColValido = new Color(0.24f, 0.82f, 0.44f, 1f);
        private static readonly Color ColInvalido = new Color(0.90f, 0.24f, 0.24f, 1f);

        private void Awake()
        {
            if (btnClaseGuerrero != null) btnClaseGuerrero.onClick.AddListener(() => { SetFocoBloque(1); SeleccionarClasePorIndice(0); });
            if (btnClaseMago != null) btnClaseMago.onClick.AddListener(() => { SetFocoBloque(1); SeleccionarClasePorIndice(1); });
            if (btnClasePicaro != null) btnClasePicaro.onClick.AddListener(() => { SetFocoBloque(1); SeleccionarClasePorIndice(2); });

            if (inputNickname != null)
                inputNickname.onValueChanged.AddListener(ValidarNicknameEnVivo);
        }

        private void Start()
        {
            _enMenu = true;
            if (menuCamera != null) menuCamera.enabled = true;
            if (mainCamera != null) mainCamera.enabled = false;

            if (modalLoginGroup != null)
            {
                modalLoginGroup.alpha = 1f;
                modalLoginGroup.interactable = true;
                modalLoginGroup.blocksRaycasts = true;
            }
            if (hudContainerGroup != null)
            {
                hudContainerGroup.alpha = 0f;
                hudContainerGroup.interactable = false;
                hudContainerGroup.blocksRaycasts = false;
            }

            SeleccionarClasePorIndice(0, emitirParticulas: false);
            ValidarNicknameEnVivo(inputNickname != null ? inputNickname.text : "");
            SetFocoBloque(1);
        }

        private void Update()
        {
            if (!_enMenu) return;

            ProcesarNavegacionTeclado();
            ProcesarRotacionPedestal();
        }

        private void ProcesarNavegacionTeclado()
        {
            bool escribiendo = inputNickname != null && inputNickname.isFocused;

            // ESCAPE: salir del InputField para poder usar A/D inmediatamente
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (escribiendo && EventSystem.current != null)
                    EventSystem.current.SetSelectedGameObject(null);
                SetFocoBloque(1);
                return;
            }

            // TAB o Flecha Arriba/Abajo: alternar foco entre Nickname (0) -> Clases (1) -> Entrar (2)
            if (Input.GetKeyDown(KeyCode.Tab) || (!escribiendo && Input.GetKeyDown(KeyCode.DownArrow)))
            {
                bool shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                int delta = shift ? -1 : 1;
                SetFocoBloque((_focoBloque + delta + 3) % 3);
                return;
            }
            if (!escribiendo && Input.GetKeyDown(KeyCode.UpArrow))
            {
                SetFocoBloque((_focoBloque + 2) % 3);
                return;
            }

            // A/D o Flechas Izquierda/Derecha: cambiar clase en bucle circular
            bool prevClase = Input.GetKeyDown(KeyCode.LeftArrow) || (!escribiendo && Input.GetKeyDown(KeyCode.A));
            bool nextClase = Input.GetKeyDown(KeyCode.RightArrow) || (!escribiendo && Input.GetKeyDown(KeyCode.D));

            if (prevClase && (!escribiendo || string.IsNullOrEmpty(inputNickname.text)))
            {
                if (escribiendo && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
                SetFocoBloque(1);
                SeleccionarClasePorIndice((_indiceClase + OrdenClases.Length - 1) % OrdenClases.Length);
                return;
            }
            if (nextClase && (!escribiendo || string.IsNullOrEmpty(inputNickname.text)))
            {
                if (escribiendo && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
                SetFocoBloque(1);
                SeleccionarClasePorIndice((_indiceClase + 1) % OrdenClases.Length);
                return;
            }

            // ENTER / RETURN: validar o entrar directamente
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                string nick = inputNickname != null ? inputNickname.text.Trim() : "";
                if (string.IsNullOrEmpty(nick) || nick.Length < 3)
                {
                    SetFocoBloque(0);
                    MarcarNicknameError();
                    if (txtEstadoLogin != null)
                        txtEstadoLogin.text = "<color=#F87171>Escribe un nickname de al menos 3 caracteres antes de entrar.</color>";
                }
                else if (btnEntrarMazmorra != null)
                {
                    SetFocoBloque(2);
                    btnEntrarMazmorra.onClick.Invoke();
                }
            }
        }

        private void SetFocoBloque(int bloque)
        {
            _focoBloque = Mathf.Clamp(bloque, 0, 2);

            if (_focoBloque == 0 && inputNickname != null)
            {
                inputNickname.Select();
                inputNickname.ActivateInputField();
            }
            else if (inputNickname != null && inputNickname.isFocused && EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }

            if (focusOutlineClases != null)
                focusOutlineClases.effectColor = _focoBloque == 1 ? ColOroActivo : ColFocoTransparente;

            if (focusOutlineEntrar != null)
                focusOutlineEntrar.effectColor = _focoBloque == 2 ? ColOroActivo : ColFocoTransparente;
        }

        private void ProcesarRotacionPedestal()
        {
            if (pedestalHeroPivot == null) return;

            if (Input.GetMouseButtonDown(0) && Input.mousePosition.x > Screen.width * 0.48f)
            {
                _arrastrando = true;
                _ultimoMouseX = Input.mousePosition.x;
            }
            else if (Input.GetMouseButtonUp(0))
            {
                _arrastrando = false;
            }

            if (_arrastrando)
            {
                float delta = Input.mousePosition.x - _ultimoMouseX;
                _ultimoMouseX = Input.mousePosition.x;
                pedestalHeroPivot.Rotate(Vector3.up, -delta * 0.45f, Space.World);
            }
            else
            {
                pedestalHeroPivot.Rotate(Vector3.up, autoRotateSpeed * Time.deltaTime, Space.World);
            }
        }

        public void SeleccionarClasePorIndice(int indice, bool emitirParticulas = true)
        {
            _indiceClase = Mathf.Clamp(indice, 0, OrdenClases.Length - 1);
            SeleccionarClase(OrdenClases[_indiceClase], emitirParticulas);
        }

        public void SeleccionarClase(string clase, bool emitirParticulas = true)
        {
            ClaseSeleccionada = clase.ToUpperInvariant();
            for (int i = 0; i < OrdenClases.Length; i++)
                if (OrdenClases[i] == ClaseSeleccionada) _indiceClase = i;

            if (previewGuerrero != null) previewGuerrero.SetActive(ClaseSeleccionada == "GUERRERO");
            if (previewMago != null) previewMago.SetActive(ClaseSeleccionada == "MAGO");
            if (previewPicaro != null) previewPicaro.SetActive(ClaseSeleccionada == "PICARO");

            if (outlineGuerrero != null) outlineGuerrero.effectColor = ClaseSeleccionada == "GUERRERO" ? ColOroActivo : ColBordeInactivo;
            if (outlineMago != null) outlineMago.effectColor = ClaseSeleccionada == "MAGO" ? ColOroActivo : ColBordeInactivo;
            if (outlinePicaro != null) outlinePicaro.effectColor = ClaseSeleccionada == "PICARO" ? ColOroActivo : ColBordeInactivo;

            switch (ClaseSeleccionada)
            {
                case "MAGO":
                    SetStats(80, 100, 8, 25, 12, "Dominio arcano devastador y reservas masivas de maná.");
                    if (txtPlacaClaseDerecha != null) txtPlacaClaseDerecha.text = "MAGO  •  ARCHIMAGO DE SOMBRAS";
                    break;
                case "PICARO":
                    SetStats(95, 50, 14, 12, 25, "Alta agilidad y golpes críticos letales x2 con dagas gemelas.");
                    if (txtPlacaClaseDerecha != null) txtPlacaClaseDerecha.text = "PÍCARO  •  ASESINO DE LA PENUMBRA";
                    break;
                default:
                    SetStats(120, 30, 20, 10, 10, "Vanguardia acorazada con gran resistencia física y fuerza brutal.");
                    if (txtPlacaClaseDerecha != null) txtPlacaClaseDerecha.text = "GUERRERO  •  VANGUARDIA ACORAZADA";
                    break;
            }

            if (emitirParticulas && classSwitchParticles != null)
            {
                classSwitchParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                classSwitchParticles.Play();
            }
        }

        private void SetStats(int hp, int mp, int fue, int intel, int agi, string desc)
        {
            if (statHP != null) { statHP.maxValue = 130; statHP.value = hp; }
            if (statMP != null) { statMP.maxValue = 110; statMP.value = mp; }
            if (statFuerza != null) { statFuerza.maxValue = 30; statFuerza.value = fue; }
            if (statInteligencia != null) { statInteligencia.maxValue = 30; statInteligencia.value = intel; }
            if (statAgilidad != null) { statAgilidad.maxValue = 30; statAgilidad.value = agi; }
            if (txtDescripcionClase != null) txtDescripcionClase.text = desc;
        }

        public void ValidarNicknameEnVivo(string texto)
        {
            if (nicknameOutline == null) return;
            bool valido = !string.IsNullOrWhiteSpace(texto) && texto.Trim().Length >= 3;
            nicknameOutline.effectColor = valido ? ColValido : ColInvalido;
        }

        public void MarcarNicknameError()
        {
            if (nicknameOutline != null) nicknameOutline.effectColor = ColInvalido;
        }

        public void SetEstadoConexionMySQL(bool conectado, string mensaje)
        {
            if (iconoEstadoMySQL != null)
                iconoEstadoMySQL.color = conectado ? ColValido : ColInvalido;
            if (txtEstadoMySQL != null)
                txtEstadoMySQL.text = mensaje;
        }

        public void IniciarTransicionAlJuego()
        {
            StartCoroutine(CorrutinaTransicionCinematica());
        }

        private IEnumerator CorrutinaTransicionCinematica()
        {
            _enMenu = false;
            float dur = 0.6f;
            float e = 0f;

            if (modalLoginGroup != null)
            {
                modalLoginGroup.interactable = false;
                modalLoginGroup.blocksRaycasts = false;
            }

            while (e < dur)
            {
                e += Time.deltaTime;
                if (modalLoginGroup != null) modalLoginGroup.alpha = 1f - (e / dur);
                yield return null;
            }

            if (modalLoginGroup != null) modalLoginGroup.gameObject.SetActive(false);
            if (menuCamera != null) menuCamera.enabled = false;
            if (mainCamera != null) mainCamera.enabled = true;

            e = 0f;
            while (e < dur)
            {
                e += Time.deltaTime;
                if (hudContainerGroup != null) hudContainerGroup.alpha = e / dur;
                yield return null;
            }

            if (hudContainerGroup != null)
            {
                hudContainerGroup.alpha = 1f;
                hudContainerGroup.interactable = true;
                hudContainerGroup.blocksRaycasts = true;
            }
        }
    }
}
