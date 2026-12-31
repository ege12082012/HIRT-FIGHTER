using UnityEngine;

namespace HirtAvcisi
{
    /// <summary>
    /// Summoned Hırt Savar ally (C skill) that hunts enemies with a chainsaw.
    /// </summary>
    public class AllyController : MonoBehaviour
    {
        public GameObject impactVfxPrefab;
        public float moveSpeed = 9.0f;
        public float attackRange = 2.6f;
        public float lifeDuration = 18f;

        private float lifeTimer;
        private float attackTimer;
        private float bobPhase;

        public void Init(GameObject impactVfx)
        {
            impactVfxPrefab = impactVfx;
            lifeTimer = lifeDuration;
            attackTimer = 0f;
        }

        private void Update()
        {
            if (GameManager.Instance == null || !GameManager.Instance.IsPlaying)
                return;

            lifeTimer -= Time.deltaTime;
            if (lifeTimer <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            if (attackTimer > 0f)
                attackTimer -= Time.deltaTime;

            EnemyController target = FindNearestEnemy();
            if (target == null) return;

            Vector3 dir = target.transform.position - transform.position;
            dir.y = 0f;
            float dist = dir.magnitude;

            if (dist > 0.1f)
            {
                Vector3 moveDir = dir / dist;
                Quaternion look = Quaternion.LookRotation(moveDir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, look, 12f * Time.deltaTime);

                if (dist > attackRange * 0.75f)
                {
                    transform.position += moveDir * (moveSpeed * Time.deltaTime);
                    bobPhase += Time.deltaTime * 14f;
                    Vector3 p = transform.position;
                    p.y = Mathf.Abs(Mathf.Sin(bobPhase)) * 0.10f;
                    transform.position = p;
                }
            }

            if (dist <= attackRange && attackTimer <= 0f)
            {
                attackTimer = 0.35f;
                float dmg = GameData.GetDamage() * 1.1f;
                target.TakeDamage(dmg);
                if (impactVfxPrefab != null)
                {
                    Instantiate(impactVfxPrefab, target.transform.position + Vector3.up * 1.0f, Quaternion.identity);
                }
            }
        }

        private EnemyController FindNearestEnemy()
        {
            EnemyController[] enemies = FindObjectsByType<EnemyController>(FindObjectsSortMode.None);
            EnemyController best = null;
            float bestDist = float.MaxValue;
            foreach (var e in enemies)
            {
                if (e.IsDead) continue;
                float d = (e.transform.position - transform.position).sqrMagnitude;
                if (d < bestDist)
                {
                    bestDist = d;
                    best = e;
                }
            }
            return best;
        }
    }
}
