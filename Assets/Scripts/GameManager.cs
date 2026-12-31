using UnityEngine;
using UnityEngine.UI;

namespace HirtAvcisi
{
    public enum GameState
    {
        Menu,
        Playing,
        Shop,
        GameOver
    }

    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public PlayerController player;
        public WaveSpawner waveSpawner;

        // UI Panels
        public GameObject menuPanel;
        public GameObject hudPanel;
        public GameObject shopPanel;
        public GameObject gameOverPanel;
        public GameObject berserkOverlay;

        // HUD Texts & Bars
        public Text hpText;
        public Image hpFill;
        public Text scoreText;
        public Text comboText;
        public Text waveText;
        public Text goldText;
        public Text dashText;
        public Image dashFill;
        public Text bannerText;
        public GameObject bossBarRoot;
        public Image bossHpFill;
        public Text bossHpText;

        // Skill Slot UI (Q, E, C)
        public Image skillQFill;
        public Text skillQText;
        public Image skillEFill;
        public Text skillEText;
        public Image skillCFill;
        public Text skillCText;

        // Menu / GameOver Texts
        public Text menuHighScoreText;
        public Text menuGoldText;
        public Text gameOverStatsText;

        // Shop Texts
        public Text shopGoldText;
        public Text dmgUpgradeText;
        public Text spdUpgradeText;
        public Text rateUpgradeText;
        public Text hpUpgradeText;
        public Text magUpgradeText;

        // Buttons (wired at runtime in Awake so they always work in builds)
        public Button startButton;
        public Button shopButton;
        public Button quitButton;
        public Button dmgButton;
        public Button spdButton;
        public Button rateButton;
        public Button hpButton;
        public Button magButton;
        public Button shopBackButton;
        public Button retryButton;
        public Button gameOverShopButton;
        public Button gameOverMenuButton;

        public bool IsPlaying => currentState == GameState.Playing;

        private GameState currentState = GameState.Menu;
        private int score;
        private int runGold;
        private int comboCount;
        private float comboTimer;
        private float bannerTimer;

        private const float ComboDuration = 3.0f;

        private void Awake()
        {
            Instance = this;
            if (startButton != null) startButton.onClick.AddListener(StartGame);
            if (shopButton != null) shopButton.onClick.AddListener(OpenShop);
            if (quitButton != null) quitButton.onClick.AddListener(QuitGame);
            if (dmgButton != null) dmgButton.onClick.AddListener(BuyDamage);
            if (spdButton != null) spdButton.onClick.AddListener(BuySpeed);
            if (rateButton != null) rateButton.onClick.AddListener(BuyFireRate);
            if (hpButton != null) hpButton.onClick.AddListener(BuyMaxHp);
            if (magButton != null) magButton.onClick.AddListener(BuyMagnet);
            if (shopBackButton != null) shopBackButton.onClick.AddListener(BackToMenu);
            if (retryButton != null) retryButton.onClick.AddListener(StartGame);
            if (gameOverShopButton != null) gameOverShopButton.onClick.AddListener(OpenShop);
            if (gameOverMenuButton != null) gameOverMenuButton.onClick.AddListener(BackToMenu);
        }

        private void Start()
        {
            SetState(GameState.Menu);
        }

        private void Update()
        {
            if (currentState != GameState.Playing) return;

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                BackToMenu();
                return;
            }

            if (comboTimer > 0f)
            {
                comboTimer -= Time.deltaTime;
                if (comboTimer <= 0f)
                    comboCount = 0;
            }

            if (bannerTimer > 0f)
            {
                bannerTimer -= Time.deltaTime;
                if (bannerTimer <= 0f && bannerText != null)
                    bannerText.gameObject.SetActive(false);
            }

            UpdateHud();
        }

        public void StartGame()
        {
            score = 0;
            runGold = 0;
            comboCount = 0;
            comboTimer = 0f;

            if (player != null) player.ResetPlayer();
            if (waveSpawner != null) waveSpawner.ResetWaves();

            SetState(GameState.Playing);
            UpdateHud();
        }

        public void OpenShop()
        {
            SetState(GameState.Shop);
            RefreshShopUI();
        }

        public void BackToMenu()
        {
            if (waveSpawner != null) waveSpawner.ClearAllEnemiesAndDrops();
            SetState(GameState.Menu);
        }

        public void QuitGame()
        {
            Application.Quit();
        }

        public void TriggerGameOver()
        {
            if (score > GameData.HighScore)
                GameData.HighScore = score;

            int wave = waveSpawner != null ? waveSpawner.CurrentWave : 1;
            if (wave > GameData.BestWave)
                GameData.BestWave = wave;

            SetState(GameState.GameOver);

            if (gameOverStatsText != null)
            {
                gameOverStatsText.text =
                    $"SKOR: {score}\n" +
                    $"EN YÜKSEK SKOR: {GameData.HighScore}\n" +
                    $"ULAŞILAN DALGA: {wave}  (Rekor: {GameData.BestWave})\n" +
                    $"TOPLANAN ALTIN: +{runGold}";
            }
        }

        public void OnEnemyKilled(int baseScore, bool isBoss)
        {
            comboCount++;
            comboTimer = ComboDuration;
            int multiplier = Mathf.Min(5, 1 + comboCount / 5);
            score += baseScore * multiplier;

            if (isBoss)
                ShowBanner("BAŞ HIRT DEVİRİLDİ! +DEV SKOR", 2.5f);
        }

        public void OnWaveCleared(int wave)
        {
            int bonusGold = 15 + wave * 5;
            AddGold(bonusGold);
            ShowBanner($"DALGA {wave} TEMİZLENDİ! +{bonusGold} ALTIN", 2.0f);
        }

        public void AddGold(int amount)
        {
            runGold += amount;
            GameData.Gold += amount;
        }

        public void ShowBanner(string msg, float duration)
        {
            if (bannerText == null) return;
            bannerText.text = msg;
            bannerText.gameObject.SetActive(true);
            bannerTimer = duration;
        }

        private void SetState(GameState state)
        {
            currentState = state;
            bool playing = (state == GameState.Playing);
            Cursor.lockState = playing ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !playing;

            if (menuPanel != null) menuPanel.SetActive(state == GameState.Menu);
            if (hudPanel != null) hudPanel.SetActive(playing);
            if (shopPanel != null) shopPanel.SetActive(state == GameState.Shop);
            if (gameOverPanel != null) gameOverPanel.SetActive(state == GameState.GameOver);
            if (berserkOverlay != null) berserkOverlay.SetActive(false);

            if (state == GameState.Menu)
            {
                if (menuHighScoreText != null)
                    menuHighScoreText.text = $"REKOR: {GameData.HighScore}  •  DALGA: {GameData.BestWave}";
                if (menuGoldText != null)
                    menuGoldText.text = $"ALTIN: {GameData.Gold}";
            }
        }

        private void UpdateHud()
        {
            if (player != null)
            {
                if (hpText != null) hpText.text = $"CAN {Mathf.CeilToInt(player.CurrentHp)}/{Mathf.CeilToInt(player.MaxHp)}";
                if (hpFill != null) hpFill.fillAmount = player.MaxHp > 0f ? player.CurrentHp / player.MaxHp : 0f;
                if (dashFill != null) dashFill.fillAmount = player.DashCooldownRatio;
                if (dashText != null)
                    dashText.text = player.DashCooldownRatio >= 0.99f ? "ATILMA [SHIFT]: HAZIR" : "ATILMA DOLUYOR...";

                if (berserkOverlay != null)
                    berserkOverlay.SetActive(player.IsBerserk);

                UpdateSkillSlot(skillQFill, skillQText, player.SpinTimer, player.SpinCooldown, "[Q] 360°", false);
                UpdateSkillSlot(skillEFill, skillEText, player.BerserkCooldownTimer, player.BerserkCooldown,
                    player.IsBerserk ? $"DELİR {player.BerserkActiveTimer:0.0}s" : "[E] DELİR", player.IsBerserk);
                UpdateSkillSlot(skillCFill, skillCText, player.SummonTimer, player.SummonCooldown, "[C] YARDIM", false);
            }

            if (scoreText != null) scoreText.text = $"SKOR: {score}";
            if (goldText != null) goldText.text = $"ALTIN: {GameData.Gold}";
            if (waveText != null && waveSpawner != null) waveText.text = $"DALGA {waveSpawner.CurrentWave}";

            if (comboText != null)
            {
                if (comboCount > 1)
                {
                    int mult = Mathf.Min(5, 1 + comboCount / 5);
                    comboText.gameObject.SetActive(true);
                    comboText.text = $"{comboCount}x KOMBO (x{mult})";
                }
                else
                {
                    comboText.gameObject.SetActive(false);
                }
            }

            if (bossBarRoot != null)
            {
                EnemyController activeBoss = null;
                foreach (var e in FindObjectsByType<EnemyController>(FindObjectsSortMode.None))
                {
                    if (e.enemyType == EnemyType.Boss && !e.IsDead)
                    {
                        activeBoss = e;
                        break;
                    }
                }

                bossBarRoot.SetActive(activeBoss != null);
                if (activeBoss != null)
                {
                    if (bossHpFill != null) bossHpFill.fillAmount = activeBoss.CurrentHp / activeBoss.MaxHp;
                    if (bossHpText != null) bossHpText.text = $"BAŞ HIRT: {Mathf.CeilToInt(activeBoss.CurrentHp)}/{Mathf.CeilToInt(activeBoss.MaxHp)}";
                }
            }
        }

        private void UpdateSkillSlot(Image fillImg, Text label, float timer, float maxCd, string readyLabel, bool activeNow)
        {
            if (fillImg != null)
                fillImg.fillAmount = activeNow ? 1f : Mathf.Clamp01(1f - (timer / maxCd));

            if (label != null)
            {
                if (activeNow)
                    label.text = readyLabel;
                else if (timer > 0.05f)
                    label.text = $"{timer:0.0}s";
                else
                    label.text = $"{readyLabel}\nHAZIR";
            }
        }

        public void BuyDamage()
        {
            int cost = GameData.GetUpgradeCost(GameData.DamageLevel);
            if (GameData.Gold >= cost) { GameData.Gold -= cost; GameData.DamageLevel++; RefreshShopUI(); }
        }

        public void BuySpeed()
        {
            int cost = GameData.GetUpgradeCost(GameData.SpeedLevel);
            if (GameData.Gold >= cost) { GameData.Gold -= cost; GameData.SpeedLevel++; RefreshShopUI(); }
        }

        public void BuyFireRate()
        {
            int cost = GameData.GetUpgradeCost(GameData.FireRateLevel);
            if (GameData.Gold >= cost) { GameData.Gold -= cost; GameData.FireRateLevel++; RefreshShopUI(); }
        }

        public void BuyMaxHp()
        {
            int cost = GameData.GetUpgradeCost(GameData.MaxHpLevel);
            if (GameData.Gold >= cost) { GameData.Gold -= cost; GameData.MaxHpLevel++; RefreshShopUI(); }
        }

        public void BuyMagnet()
        {
            int cost = GameData.GetUpgradeCost(GameData.MagnetLevel);
            if (GameData.Gold >= cost) { GameData.Gold -= cost; GameData.MagnetLevel++; RefreshShopUI(); }
        }

        private void RefreshShopUI()
        {
            if (shopGoldText != null) shopGoldText.text = $"MEVCUT ALTIN: {GameData.Gold}";
            if (dmgUpgradeText != null) dmgUpgradeText.text = $"TESTERE HASARI (Sv.{GameData.DamageLevel})  •  {GameData.GetUpgradeCost(GameData.DamageLevel)} Altın";
            if (spdUpgradeText != null) spdUpgradeText.text = $"KOŞU HIZI (Sv.{GameData.SpeedLevel})  •  {GameData.GetUpgradeCost(GameData.SpeedLevel)} Altın";
            if (rateUpgradeText != null) rateUpgradeText.text = $"TESTERE DEVRİ (Sv.{GameData.FireRateLevel})  •  {GameData.GetUpgradeCost(GameData.FireRateLevel)} Altın";
            if (hpUpgradeText != null) hpUpgradeText.text = $"MAKSİMUM CAN (Sv.{GameData.MaxHpLevel})  •  {GameData.GetUpgradeCost(GameData.MaxHpLevel)} Altın";
            if (magUpgradeText != null) magUpgradeText.text = $"ALTIN MIKNATISI (Sv.{GameData.MagnetLevel})  •  {GameData.GetUpgradeCost(GameData.MagnetLevel)} Altın";
        }
    }
}
