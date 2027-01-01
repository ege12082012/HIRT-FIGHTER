using UnityEngine;

namespace HirtAvcisi
{
    public class WaveSpawner : MonoBehaviour
    {
        public GameObject gruntPrefab;
        public GameObject runnerPrefab;
        public GameObject bossPrefab;
        public GameObject goldCoinPrefab;

        // Acik dunyada dusmanlar oyuncunun etrafinda dogar.
        [HideInInspector] public Transform spawnCenter;
        [HideInInspector] public float spawnLimit = 23f;

        public int CurrentWave { get; private set; } = 1;
        public int EnemiesRemainingInWave { get; private set; }

        private int enemiesToSpawn;
        private float spawnTimer;
        private float waveDelayTimer;
        private bool waveInProgress;

        public void ResetWaves()
        {
            CurrentWave = 1;
            ClearAllEnemiesAndDrops();
            StartWave(1);
        }

        public void ClearAllEnemiesAndDrops()
        {
            foreach (var e in FindObjectsByType<EnemyController>(FindObjectsSortMode.None))
                Destroy(e.gameObject);
            foreach (var c in FindObjectsByType<GoldCoin>(FindObjectsSortMode.None))
                Destroy(c.gameObject);
            foreach (var p in FindObjectsByType<Projectile>(FindObjectsSortMode.None))
                Destroy(p.gameObject);
        }

        private void StartWave(int wave)
        {
            CurrentWave = wave;
            enemiesToSpawn = 6 + wave * 4;
            spawnTimer = 0.4f;
            waveInProgress = true;

            if (wave % 3 == 0)
            {
                SpawnEnemy(EnemyType.Boss);
                if (GameManager.Instance != null)
                    GameManager.Instance.ShowBanner($"DALGA {wave} - BAŞ HIRT GELDİ!", 3.0f);
            }
            else
            {
                if (GameManager.Instance != null)
                    GameManager.Instance.ShowBanner($"DALGA {wave} BAŞLADI!", 2.0f);
            }
        }

        private void Update()
        {
            if (GameManager.Instance == null || !GameManager.Instance.IsPlaying)
                return;

            if (!waveInProgress)
            {
                waveDelayTimer -= Time.deltaTime;
                if (waveDelayTimer <= 0f)
                {
                    StartWave(CurrentWave + 1);
                }
                return;
            }

            if (enemiesToSpawn > 0)
            {
                spawnTimer -= Time.deltaTime;
                if (spawnTimer <= 0f)
                {
                    EnemyType t = (CurrentWave >= 2 && Random.value < 0.35f) ? EnemyType.Runner : EnemyType.Grunt;
                    SpawnEnemy(t);
                    enemiesToSpawn--;
                    spawnTimer = Mathf.Max(0.28f, 1.15f - CurrentWave * 0.06f);
                }
            }
            else
            {
                int alive = FindObjectsByType<EnemyController>(FindObjectsSortMode.None).Length;
                EnemiesRemainingInWave = alive;
                if (alive == 0)
                {
                    waveInProgress = false;
                    waveDelayTimer = 2.2f;
                    GameManager.Instance.OnWaveCleared(CurrentWave);
                }
            }
        }

        private void SpawnEnemy(EnemyType type)
        {
            GameObject prefab = type switch
            {
                EnemyType.Runner => runnerPrefab,
                EnemyType.Boss => bossPrefab,
                _ => gruntPrefab
            };

            if (prefab == null) return;

            float angle = Random.Range(0f, Mathf.PI * 2f);
            float radius = 21f;
            Vector3 spawnPos = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);

            if (spawnCenter != null)
            {
                spawnPos += new Vector3(spawnCenter.position.x, 0f, spawnCenter.position.z);
                // Sinirin disina tasarsa ters tarafa al
                if (Mathf.Abs(spawnPos.x) > spawnLimit) spawnPos.x = 2f * spawnCenter.position.x - spawnPos.x;
                if (Mathf.Abs(spawnPos.z) > spawnLimit) spawnPos.z = 2f * spawnCenter.position.z - spawnPos.z;
            }

            GameObject go = Instantiate(prefab, spawnPos, Quaternion.identity);
            EnemyController enemy = go.GetComponent<EnemyController>();
            if (enemy != null)
            {
                enemy.Init(type, CurrentWave, goldCoinPrefab);
            }
        }
    }
}
