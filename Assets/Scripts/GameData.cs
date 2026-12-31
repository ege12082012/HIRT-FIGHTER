using UnityEngine;

namespace HirtAvcisi
{
    public static class GameData
    {
        private const string KeyGold = "HA_Gold";
        private const string KeyHighScore = "HA_HighScore";
        private const string KeyBestWave = "HA_BestWave";
        private const string KeyDmgLvl = "HA_DmgLvl";
        private const string KeySpdLvl = "HA_SpdLvl";
        private const string KeyRateLvl = "HA_RateLvl";
        private const string KeyHpLvl = "HA_HpLvl";
        private const string KeyMagLvl = "HA_MagLvl";

        public static int Gold
        {
            get => PlayerPrefs.GetInt(KeyGold, 0);
            set { PlayerPrefs.SetInt(KeyGold, Mathf.Max(0, value)); PlayerPrefs.Save(); }
        }

        public static int HighScore
        {
            get => PlayerPrefs.GetInt(KeyHighScore, 0);
            set { PlayerPrefs.SetInt(KeyHighScore, Mathf.Max(0, value)); PlayerPrefs.Save(); }
        }

        public static int BestWave
        {
            get => PlayerPrefs.GetInt(KeyBestWave, 1);
            set { PlayerPrefs.SetInt(KeyBestWave, Mathf.Max(1, value)); PlayerPrefs.Save(); }
        }

        public static int DamageLevel
        {
            get => PlayerPrefs.GetInt(KeyDmgLvl, 1);
            set { PlayerPrefs.SetInt(KeyDmgLvl, value); PlayerPrefs.Save(); }
        }

        public static int SpeedLevel
        {
            get => PlayerPrefs.GetInt(KeySpdLvl, 1);
            set { PlayerPrefs.SetInt(KeySpdLvl, value); PlayerPrefs.Save(); }
        }

        public static int FireRateLevel
        {
            get => PlayerPrefs.GetInt(KeyRateLvl, 1);
            set { PlayerPrefs.SetInt(KeyRateLvl, value); PlayerPrefs.Save(); }
        }

        public static int MaxHpLevel
        {
            get => PlayerPrefs.GetInt(KeyHpLvl, 1);
            set { PlayerPrefs.SetInt(KeyHpLvl, value); PlayerPrefs.Save(); }
        }

        public static int MagnetLevel
        {
            get => PlayerPrefs.GetInt(KeyMagLvl, 1);
            set { PlayerPrefs.SetInt(KeyMagLvl, value); PlayerPrefs.Save(); }
        }

        public static int GetUpgradeCost(int currentLevel) => 25 * currentLevel * currentLevel;

        public static float GetDamage() => 20f + (DamageLevel - 1) * 10f;
        public static float GetMoveSpeed() => 7.5f + (SpeedLevel - 1) * 0.7f;
        public static float GetFireInterval() => Mathf.Max(0.14f, 0.55f - (FireRateLevel - 1) * 0.05f);
        public static float GetMaxHp() => 100f + (MaxHpLevel - 1) * 25f;
        public static float GetMagnetRadius() => 3.5f + (MagnetLevel - 1) * 1.2f;
        public static int GetProjectileCount() => 1 + (DamageLevel - 1) / 3;
    }
}
