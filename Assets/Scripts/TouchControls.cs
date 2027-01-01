using UnityEngine;

namespace HirtAvcisi
{
    // Telefon kontrolleri: sol yarida joystick, sagda bakis ve dugmeler.
    [DefaultExecutionOrder(-100)]
    public class TouchControls : MonoBehaviour
    {
        public static bool Active { get; private set; }
        public static Vector2 Move, Look;
        public static bool Attack, Jump, Dash, Spin, Berserk, Summon;

        private static readonly string[] Names = { "VUR", "ZIPLA", "ATIL", "360°", "DELİR", "DOST" };
        private int moveFinger = -1;
        private Vector2 moveStart;
        private GUIStyle style;

        [RuntimeInitializeOnLoadMethod]
        private static void Create()
        {
            if (!Application.isMobilePlatform) return;
            Active = true;
            Input.simulateMouseWithTouches = false;
            Application.targetFrameRate = 60;
            DontDestroyOnLoad(new GameObject("TouchControls", typeof(TouchControls)));
        }

        private static bool Playing => GameManager.Instance != null && GameManager.Instance.IsPlaying;

        // Ekran koordinati (sol alt kose 0,0)
        private static Rect ButtonRect(int i)
        {
            float u = Screen.height / 100f;
            float r = Screen.width;
            if (i == 0) return new Rect(r - 30 * u, 14 * u, 22 * u, 22 * u);
            if (i == 1) return new Rect(r - 47 * u, 6 * u, 14 * u, 14 * u);
            if (i == 2) return new Rect(r - 47 * u, 23 * u, 14 * u, 14 * u);
            return new Rect(r - (52 - (i - 3) * 15) * u, 42 * u, 13 * u, 13 * u);
        }

        private void Update()
        {
            Move = Look = Vector2.zero;
            Attack = Jump = Dash = Spin = Berserk = Summon = false;
            if (!Playing) { moveFinger = -1; return; }

            foreach (Touch t in Input.touches)
            {
                bool ended = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled;
                if (t.phase == TouchPhase.Began && moveFinger < 0 && t.position.x < Screen.width * 0.4f)
                {
                    moveFinger = t.fingerId;
                    moveStart = t.position;
                }
                if (t.fingerId == moveFinger)
                {
                    Move = Vector2.ClampMagnitude((t.position - moveStart) / (Screen.height * 0.12f), 1f);
                    if (ended) moveFinger = -1;
                    continue;
                }

                bool began = t.phase == TouchPhase.Began;
                int hit = -1;
                for (int i = 0; i < Names.Length; i++)
                    if (ButtonRect(i).Contains(t.rawPosition)) hit = i;

                if (hit == 0 && !ended) Attack = true;
                if (began && hit == 1) Jump = true;
                if (began && hit == 2) Dash = true;
                if (began && hit == 3) Spin = true;
                if (began && hit == 4) Berserk = true;
                if (began && hit == 5) Summon = true;

                // VUR'a basili parmakla da etrafa bakilabilir
                if (hit <= 0 && t.phase == TouchPhase.Moved)
                    Look += t.deltaPosition * (180f / Screen.height);
            }
        }

        private void OnGUI()
        {
            if (!Playing) return;
            if (style == null)
                style = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            style.fontSize = Screen.height / 35;

            for (int i = 0; i < Names.Length; i++)
            {
                Rect r = ButtonRect(i);
                r.y = Screen.height - r.y - r.height;
                GUI.Box(r, Names[i], style);
            }
        }
    }
}
