using UnityEngine;
using UnityEngine.UI;

namespace HirtAvcisi
{
    public class MapSwitcher : MonoBehaviour
    {
        public GameObject arena;
        public GameObject street;
        public GameObject world;
        public Transform buildings;
        public PlayerController player;
        public WaveSpawner spawner;
        public Button button;
        public Text label;

        private static readonly string[] Names = { "ARENA", "MAHALLE", "AÇIK DÜNYA" };
        private int map;

        private void Start()
        {
            button.onClick.AddListener(() => Apply((map + 1) % Names.Length));
            Apply(PlayerPrefs.GetInt("HA_Map", 0));
        }

        private void Apply(int index)
        {
            map = index;
            arena.SetActive(map == 0);
            street.SetActive(map == 1);
            world.SetActive(map == 2);
            player.arenaHalfSize = map == 2 ? 98f : 23f;
            spawner.spawnCenter = map == 2 ? player.transform : null;
            spawner.spawnLimit = player.arenaHalfSize;
            label.text = "HARİTA: " + Names[map];
            PlayerPrefs.SetInt("HA_Map", map);
        }

        // Oyuncu binalarin icinden gecemesin
        private void LateUpdate()
        {
            if (map != 2) return;
            Vector3 p = player.transform.position;
            foreach (Transform b in buildings)
            {
                float halfX = b.localScale.x * 0.5f + 0.5f;
                float halfZ = b.localScale.z * 0.5f + 0.5f;
                float dx = p.x - b.position.x;
                float dz = p.z - b.position.z;
                if (Mathf.Abs(dx) >= halfX || Mathf.Abs(dz) >= halfZ) continue;

                if (halfX - Mathf.Abs(dx) < halfZ - Mathf.Abs(dz))
                    p.x = b.position.x + Mathf.Sign(dx) * halfX;
                else
                    p.z = b.position.z + Mathf.Sign(dz) * halfZ;
                player.transform.position = p;
            }
        }
    }
}
