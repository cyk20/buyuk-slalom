using UnityEngine;

namespace BuyukSlalom
{
    /// <summary>
    /// Menüdeki döner kayakçı (dolap ve yeni kariyer ekranları): Resources/MenuKayakci modeli, kendi ışığı ve
    /// kamerasıyla saydam zeminli bir dokuya çizilir. Model üretilmemişse (hiç pist kurulmadıysa) görünmez.
    /// </summary>
    public class SkierPreview
    {
        public const string ResourceName = "MenuKayakci";
        const int Width = 900, Height = 1200;
        static readonly Vector3 Stage = new Vector3(0f, -500f, 0f);

        GameObject root, body;
        Camera cam;
        RenderTexture rt;
        bool failed;
        Transform head;
        float angle = 200f, close, time;

        public bool Available => body != null;
        public Texture Texture => rt;

        /// <summary>Update içinde çağrılır. visible: bu ekranda gösteriliyor mu; bust: baş ve omuz yakın çekimi.</summary>
        public void Tick(bool visible, bool bust, float dt)
        {
            if (visible && root == null && !failed) Create();
            if (root == null) return;
            if (root.activeSelf != visible) root.SetActive(visible);
            if (!visible) return;
            close = Mathf.MoveTowards(close, bust ? 1f : 0f, dt * 2.5f);
            // Tam boyda yavaşça döner; yakın çekimde yüzü kameraya dönük kalıp iki yana salınır.
            time += dt;
            angle = Mathf.Repeat(angle + dt * 22f, 360f);
            float k = Mathf.SmoothStep(0f, 1f, close);
            body.transform.localRotation = Quaternion.Euler(0f, Mathf.LerpAngle(angle, 180f + 42f * Mathf.Sin(time * 0.5f), k), 0f);
            var full = Stage + new Vector3(0f, 0.8f, 0f);
            var look = Vector3.Lerp(full, head != null ? head.position + new Vector3(0f, -0.12f, 0f) : full, k);
            cam.transform.position = look + new Vector3(0f, Mathf.Lerp(0.45f, 0.02f, k), Mathf.Lerp(-7.6f, -3.1f, k));
            cam.transform.LookAt(look);
        }

        public void Appearance(int skin, int hairStyle, int hairColor)
        {
            if (body != null) body.GetComponent<SkierAppearance>().Apply(skin, hairStyle, hairColor);
        }

        public void Wear(string suit, string helmet, string goggles)
        {
            if (body != null) body.GetComponent<SkierCosmetics>().Wear(suit, helmet, goggles);
        }

        void Create()
        {
            var prefab = Resources.Load<GameObject>(ResourceName);
            if (prefab == null) { failed = true; return; }
            root = new GameObject("MenuKayakciSahnesi");
            root.transform.position = Stage;
            body = Object.Instantiate(prefab, root.transform);
            body.transform.localPosition = Vector3.zero;
            head = body.GetComponent<SkierRig>().head;
            if (body.GetComponent<SkierAppearance>() == null) body.AddComponent<SkierAppearance>();
            if (body.GetComponent<SkierCosmetics>() == null) body.AddComponent<SkierCosmetics>();

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.52f, 0.57f, 0.66f);
            Light(new Vector3(38f, 28f, 0f), new Color(1f, 0.96f, 0.9f), 1.5f);
            Light(new Vector3(20f, 205f, 0f), new Color(0.7f, 0.82f, 1f), 0.7f);

            rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4, name = "MenuKayakci", hideFlags = HideFlags.HideAndDontSave };
            var camGo = new GameObject("MenuKayakciKamera");
            camGo.transform.SetParent(root.transform, false);
            cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            cam.fieldOfView = 24f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 30f;
            cam.allowHDR = false;
            cam.targetTexture = rt;
        }

        void Light(Vector3 euler, Color c, float intensity)
        {
            var go = new GameObject("Isik");
            go.transform.SetParent(root.transform, false);
            go.transform.rotation = Quaternion.Euler(euler);
            var l = go.AddComponent<Light>();
            l.type = LightType.Directional;
            l.color = c;
            l.intensity = intensity;
        }

        public void Release()
        {
            if (cam != null) cam.targetTexture = null;
            if (rt != null) { rt.Release(); Object.Destroy(rt); }
            if (root != null) Object.Destroy(root);
        }
    }
}
