using UnityEngine;

namespace HirtAvcisi
{
    public enum EnemyType
    {
        Grunt,
        Runner,
        Boss
    }

    public class EnemyController : MonoBehaviour
    {
        public EnemyType enemyType = EnemyType.Grunt;
        public GameObject goldCoinPrefab;

        public float MaxHp { get; private set; }
        public float CurrentHp { get; private set; }
        public bool IsDead { get; private set; }

        private float moveSpeed;
        private float contactDamage;
        private int scoreValue;
        private int goldDrop;

        private Transform playerTransform;
        private PlayerController playerController;
        private float attackCooldown;
        private float hitFlashTimer;
        private float bossDashTimer = 4f;
        private float bobPhase;

        private Renderer[] renderers;
        private Color[] originalColors;

        private void Awake()
        {
            renderers = GetComponentsInChildren<Renderer>();
            originalColors = new Color[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i].material.HasProperty("_BaseColor"))
                    originalColors[i] = renderers[i].material.GetColor("_BaseColor");
                else if (renderers[i].material.HasProperty("_Color"))
                    originalColors[i] = renderers[i].material.color;
            }
        }

        public void Init(EnemyType type, int wave, GameObject coinPrefab)
        {
            enemyType = type;
            goldCoinPrefab = coinPrefab;
            bobPhase = Random.Range(0f, Mathf.PI * 2f);

            float waveScale = 1f + (wave - 1) * 0.22f;

            switch (type)
            {
                case EnemyType.Runner:
                    MaxHp = 30f * waveScale;
                    moveSpeed = Mathf.Min(8.5f, 5.4f + wave * 0.15f);
                    contactDamage = 10f + wave * 1.2f;
                    scoreValue = 20;
                    goldDrop = 6;
                    break;
                case EnemyType.Boss:
                    MaxHp = 380f * waveScale;
                    moveSpeed = 3.4f + wave * 0.08f;
                    contactDamage = 25f + wave * 2f;
                    scoreValue = 250;
                    goldDrop = 45;
                    break;
                default: // Grunt
                    MaxHp = 55f * waveScale;
                    moveSpeed = Mathf.Min(6.5f, 3.6f + wave * 0.12f);
                    contactDamage = 14f + wave * 1.5f;
                    scoreValue = 15;
                    goldDrop = 5;
                    break;
            }

            CurrentHp = MaxHp;
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null)
            {
                playerTransform = p.transform;
                playerController = p.GetComponent<PlayerController>();
            }
        }

        private void Update()
        {
            if (IsDead || GameManager.Instance == null || !GameManager.Instance.IsPlaying)
                return;

            if (hitFlashTimer > 0f)
            {
                hitFlashTimer -= Time.deltaTime;
                if (hitFlashTimer <= 0f) RestoreColors();
            }

            if (attackCooldown > 0f)
                attackCooldown -= Time.deltaTime;

            if (playerTransform == null) return;

            Vector3 dir = playerTransform.position - transform.position;
            dir.y = 0f;
            float dist = dir.magnitude;

            if (dist > 0.1f)
            {
                Vector3 moveDir = dir / dist;
                float spd = moveSpeed;

                if (enemyType == EnemyType.Boss)
                {
                    bossDashTimer -= Time.deltaTime;
                    if (bossDashTimer <= 0f)
                    {
                        spd *= 3.2f;
                        if (bossDashTimer <= -0.6f) bossDashTimer = 4.5f;
                    }
                }

                transform.position += moveDir * (spd * Time.deltaTime);

                // Bobbing animation
                bobPhase += Time.deltaTime * (spd * 2.5f);
                Vector3 pos = transform.position;
                pos.y = Mathf.Abs(Mathf.Sin(bobPhase)) * 0.12f;
                transform.position = pos;

                Quaternion look = Quaternion.LookRotation(moveDir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, look, 10f * Time.deltaTime);
            }

            float hitRadius = enemyType == EnemyType.Boss ? 1.8f : 1.15f;
            if (dist < hitRadius && attackCooldown <= 0f && playerController != null)
            {
                attackCooldown = 0.8f;
                playerController.TakeDamage(contactDamage);
            }
        }

        public void TakeDamage(float dmg)
        {
            if (IsDead) return;
            CurrentHp -= dmg;
            FlashWhite();

            if (CurrentHp <= 0f)
            {
                Die();
            }
        }

        private void Die()
        {
            IsDead = true;

            if (goldCoinPrefab != null)
            {
                int coins = enemyType == EnemyType.Boss ? 5 : 1;
                int perCoin = Mathf.Max(1, goldDrop / coins);
                for (int i = 0; i < coins; i++)
                {
                    Vector3 offset = new Vector3(Random.Range(-0.8f, 0.8f), 0.3f, Random.Range(-0.8f, 0.8f));
                    GameObject coinObj = Instantiate(goldCoinPrefab, transform.position + offset, Quaternion.identity);
                    GoldCoin coin = coinObj.GetComponent<GoldCoin>();
                    if (coin != null) coin.value = perCoin;
                }
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnEnemyKilled(scoreValue, enemyType == EnemyType.Boss);
            }

            Destroy(gameObject);
        }

        private void FlashWhite()
        {
            hitFlashTimer = 0.09f;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i].material.HasProperty("_BaseColor"))
                    renderers[i].material.SetColor("_BaseColor", Color.white);
                else if (renderers[i].material.HasProperty("_Color"))
                    renderers[i].material.color = Color.white;
            }
        }

        private void RestoreColors()
        {
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i].material.HasProperty("_BaseColor"))
                    renderers[i].material.SetColor("_BaseColor", originalColors[i]);
                else if (renderers[i].material.HasProperty("_Color"))
                    renderers[i].material.color = originalColors[i];
            }
        }
    }
}
