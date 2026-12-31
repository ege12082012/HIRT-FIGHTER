using UnityEngine;

namespace HirtAvcisi
{
    /// <summary>
    /// Plays a 4x2 (8-frame) transparent sprite atlas billboard over 0.25s.
    /// </summary>
    public class SpriteAtlasVfx : MonoBehaviour
    {
        public float duration = 0.25f;
        public int columns = 4;
        public int rows = 2;

        private Renderer quadRenderer;
        private Material matInstance;
        private float elapsed;

        private void Awake()
        {
            quadRenderer = GetComponentInChildren<Renderer>();
            if (quadRenderer != null)
            {
                matInstance = quadRenderer.material;
                matInstance.mainTextureScale = new Vector2(1f / columns, 1f / rows);
                SetFrame(0);
            }
        }

        private void Update()
        {
            if (Camera.main != null)
            {
                transform.LookAt(transform.position + Camera.main.transform.forward);
            }

            elapsed += Time.deltaTime;
            if (elapsed >= duration)
            {
                Destroy(gameObject);
                return;
            }

            int totalFrames = columns * rows;
            int frame = Mathf.Clamp(Mathf.FloorToInt((elapsed / duration) * totalFrames), 0, totalFrames - 1);
            SetFrame(frame);
        }

        private void SetFrame(int frame)
        {
            if (matInstance == null) return;
            int col = frame % columns;
            int rowFromTop = frame / columns;
            // Unity UV y=0 is bottom, so top row is row 1 (offset 0.5), bottom row is row 0 (offset 0.0)
            float u = col / (float)columns;
            float v = (rows - 1 - rowFromTop) / (float)rows;
            matInstance.mainTextureOffset = new Vector2(u, v);
        }
    }
}
