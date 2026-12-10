using UnityEngine;
using UnityEngine.UI;

namespace MazmorraDeSombras
{
    /// <summary>
    /// Texto flotante 3D de daño en combate (-28 o ¡CRÍTICO -56! en dorado grande).
    /// </summary>
    public class FloatingDamageText : MonoBehaviour
    {
        private float _tiempoVida = 1.15f;
        private float _velocidadSubida = 1.4f;
        private Text _texto;
        private float _transcurrido;

        public static void Spawn(Vector3 worldPos, string contenido, bool esCritico)
        {
            var go = new GameObject("FloatingDamageText");
            go.transform.position = worldPos;
            go.transform.localScale = Vector3.one * (esCritico ? 0.018f : 0.013f);

            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(320, 70);

            var txtGO = new GameObject("Text");
            txtGO.transform.SetParent(go.transform, false);
            var tRt = txtGO.AddComponent<RectTransform>();
            tRt.anchorMin = Vector2.zero; tRt.anchorMax = Vector2.one;
            tRt.offsetMin = Vector2.zero; tRt.offsetMax = Vector2.zero;

            var txt = txtGO.AddComponent<Text>();
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.text = contenido;
            txt.fontSize = esCritico ? 34 : 26;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = esCritico ? new Color(1f, 0.84f, 0.16f, 1f) : new Color(1f, 0.30f, 0.25f, 1f);
            txt.raycastTarget = false;

            var sh = txtGO.AddComponent<Shadow>();
            sh.effectColor = Color.black;
            sh.effectDistance = new Vector2(2, -2);

            var comp = go.AddComponent<FloatingDamageText>();
            comp._texto = txt;
        }

        private void Update()
        {
            _transcurrido += Time.deltaTime;
            transform.position += Vector3.up * (_velocidadSubida * Time.deltaTime);

            if (Camera.main != null)
            {
                transform.LookAt(Camera.main.transform);
                transform.Rotate(0f, 180f, 0f);
            }

            if (_texto != null)
            {
                Color c = _texto.color;
                c.a = Mathf.Clamp01(1f - (_transcurrido / _tiempoVida));
                _texto.color = c;
            }

            if (_transcurrido >= _tiempoVida)
                Destroy(gameObject);
        }
    }
}
