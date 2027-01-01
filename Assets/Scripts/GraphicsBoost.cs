using System.Collections.Generic;
using UnityEngine;

namespace HirtAvcisi
{
    // Oyun acilinca kameraya efektleri ekler, haritalara PBR yuzey ve isik verir.
    public class GraphicsBoost : MonoBehaviour
    {
        private Material post;
        private Camera cam;
        private Light sun;
        private ReflectionProbe probe;
        private MapSwitcher maps;
        private GameObject activeMap;

        [RuntimeInitializeOnLoadMethod]
        private static void Create()
        {
            if (Camera.main != null) Camera.main.gameObject.AddComponent<GraphicsBoost>();
        }

        private void Start()
        {
            cam = GetComponent<Camera>();
            cam.allowHDR = true;
            cam.depthTextureMode |= DepthTextureMode.Depth;
            cam.backgroundColor = new Color(0.32f, 0.22f, 0.30f);
            post = new Material(Resources.Load<Shader>("HirtPost"));

            bool mobile = Application.isMobilePlatform;
            QualitySettings.shadowDistance = mobile ? 35f : 90f;
            QualitySettings.pixelLightCount = mobile ? 3 : 8;
            QualitySettings.antiAliasing = mobile ? 2 : 4;

            // Aksam gunesi
            sun = FindAnyObjectByType<Light>();
            sun.transform.rotation = Quaternion.Euler(22f, -35f, 0f);
            sun.color = new Color(1f, 0.72f, 0.48f);
            sun.intensity = 1.4f;
            RenderSettings.ambientLight = new Color(0.28f, 0.30f, 0.45f);

            maps = FindAnyObjectByType<MapSwitcher>();
            var cache = new Dictionary<Material, Material>();
            Shader pbr = Resources.Load<Shader>("HirtPBR");
            foreach (GameObject map in new[] { maps.arena, maps.street, maps.world })
            {
                foreach (Renderer r in map.GetComponentsInChildren<Renderer>(true))
                {
                    Material old = r.sharedMaterial;
                    if (old == null || (old.HasProperty("_MainTex") && old.mainTexture != null)) continue;
                    if (!cache.TryGetValue(old, out Material m))
                    {
                        m = new Material(pbr);
                        m.color = old.color;
                        if (old.IsKeywordEnabled("_EMISSION")) m.SetColor("_EmissionColor", old.GetColor("_EmissionColor"));
                        if (old.name.Contains("Road") || old.name.Contains("Asphalt") || old.name.Contains("Floor"))
                            m.SetFloat("_Wet", 1f);
                        cache[old] = m;
                    }
                    r.sharedMaterial = m;
                }

                foreach (Transform t in map.GetComponentsInChildren<Transform>(true))
                {
                    if (!t.name.StartsWith("Lamp") && !t.name.StartsWith("StreetLamp")) continue;
                    var lamp = new GameObject("Glow").AddComponent<Light>();
                    lamp.transform.position = t.position + Vector3.up * 3.6f;
                    lamp.transform.SetParent(t, true);
                    lamp.color = new Color(1f, 0.7f, 0.35f);
                    lamp.range = 14f;
                    lamp.intensity = 2.2f;
                }
            }

            probe = new GameObject("Reflections").AddComponent<ReflectionProbe>();
            probe.transform.position = new Vector3(0f, 3f, 0f);
            probe.size = new Vector3(220f, 60f, 220f);
            probe.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime;
            probe.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.ViaScripting;
            probe.clearFlags = UnityEngine.Rendering.ReflectionProbeClearFlags.SolidColor;
            probe.backgroundColor = cam.backgroundColor;
        }

        private void LateUpdate()
        {
            GameObject now = maps.world.activeSelf ? maps.world : maps.street.activeSelf ? maps.street : maps.arena;
            if (now == activeMap) return;
            activeMap = now;
            probe.RenderProbe();
        }

        private void OnRenderImage(RenderTexture src, RenderTexture dst)
        {
            var bloom = RenderTexture.GetTemporary(src.width / 4, src.height / 4, 0, src.format);
            Graphics.Blit(src, bloom, post, 0);

            Vector3 sunPos = cam.WorldToViewportPoint(cam.transform.position - sun.transform.forward * 100f);
            post.SetVector("_SunPos", sunPos);
            post.SetFloat("_Rays", Application.isMobilePlatform ? 0f : 1f);
            post.SetColor("_FogColor", cam.backgroundColor);
            post.SetTexture("_BloomTex", bloom);
            Graphics.Blit(src, dst, post, 1);
            RenderTexture.ReleaseTemporary(bloom);
        }
    }
}
