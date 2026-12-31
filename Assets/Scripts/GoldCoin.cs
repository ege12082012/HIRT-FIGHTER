using UnityEngine;

namespace HirtAvcisi
{
    public class GoldCoin : MonoBehaviour
    {
        public int value = 5;
        private Transform player;
        private float lifeTimer = 25f;

        private void Start()
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }

        private void Update()
        {
            transform.Rotate(0f, 180f * Time.deltaTime, 0f, Space.World);

            lifeTimer -= Time.deltaTime;
            if (lifeTimer <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            if (player == null) return;

            float dist = Vector3.Distance(transform.position, player.position);
            float magnetRange = GameData.GetMagnetRadius();
            if (dist < magnetRange)
            {
                Vector3 dir = (player.position + Vector3.up * 0.6f - transform.position).normalized;
                transform.position += dir * (14f * Time.deltaTime);
            }

            if (dist < 1.1f)
            {
                if (GameManager.Instance != null)
                    GameManager.Instance.AddGold(value);
                Destroy(gameObject);
            }
        }
    }
}
