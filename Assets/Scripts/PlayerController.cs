using UnityEngine;

namespace HirtAvcisi
{
    public class PlayerController : MonoBehaviour
    {
        public Transform cameraTransform;
        public Transform weaponViewModel;
        public GameObject swingVfxPrefab;
        public GameObject impactVfxPrefab;
        public GameObject allyPrefab;
        public float arenaHalfSize = 23f;
        public float mouseSensitivity = 2.2f;

        public float CurrentHp { get; private set; }
        public float MaxHp { get; private set; }
        public float DashCooldownRatio => Mathf.Clamp01(1f - (dashCooldownTimer / dashCooldown));

        // Skill Cooldowns & States
        public float SpinCooldown => 8f;
        public float BerserkCooldown => 16f;
        public float SummonCooldown => 20f;

        public float SpinTimer { get; private set; }
        public float BerserkCooldownTimer { get; private set; }
        public float BerserkActiveTimer { get; private set; }
        public float SummonTimer { get; private set; }
        public bool IsBerserk => BerserkActiveTimer > 0f;

        private float pitch;
        private float verticalVelocity;
        private bool isGrounded = true;

        private float attackTimer;
        private float invulnTimer;
        private float dashCooldown = 2.2f;
        private float dashCooldownTimer;
        private float dashDurationTimer;
        private Vector3 dashDir;

        private float bobTimer;
        private float sawThrust;
        private float sawSwingAngle;
        private float spinAnimTimer;
        private float shakeTimer;
        private float shakeIntensity;
        private readonly Vector3 weaponBaseLocalPos = new Vector3(0.35f, -0.30f, 0.60f);

        public void ResetPlayer()
        {
            MaxHp = GameData.GetMaxHp();
            CurrentHp = MaxHp;
            transform.position = Vector3.zero;
            transform.rotation = Quaternion.identity;
            pitch = 0f;
            verticalVelocity = 0f;
            isGrounded = true;
            invulnTimer = 0f;
            dashCooldownTimer = 0f;
            dashDurationTimer = 0f;
            attackTimer = 0f;
            sawThrust = 0f;
            sawSwingAngle = 0f;
            spinAnimTimer = 0f;
            SpinTimer = 0f;
            BerserkCooldownTimer = 0f;
            BerserkActiveTimer = 0f;
            SummonTimer = 0f;

            foreach (var ally in FindObjectsByType<AllyController>(FindObjectsSortMode.None))
                Destroy(ally.gameObject);

            if (cameraTransform != null)
                cameraTransform.localRotation = Quaternion.identity;
            if (weaponViewModel != null)
            {
                weaponViewModel.localPosition = weaponBaseLocalPos;
                weaponViewModel.localRotation = Quaternion.identity;
            }
        }

        private void Update()
        {
            if (GameManager.Instance == null || !GameManager.Instance.IsPlaying)
                return;

            if (invulnTimer > 0f) invulnTimer -= Time.deltaTime;
            if (dashCooldownTimer > 0f) dashCooldownTimer -= Time.deltaTime;
            if (SpinTimer > 0f) SpinTimer -= Time.deltaTime;
            if (BerserkCooldownTimer > 0f) BerserkCooldownTimer -= Time.deltaTime;
            if (BerserkActiveTimer > 0f) BerserkActiveTimer -= Time.deltaTime;
            if (SummonTimer > 0f) SummonTimer -= Time.deltaTime;
            if (spinAnimTimer > 0f) spinAnimTimer -= Time.deltaTime;

            HandleMouseLook();
            HandleMovement();
            HandleSkills();
            HandleChainsawAttack();
            UpdateWeaponViewModel();
        }

        private void HandleMouseLook()
        {
            float mx = TouchControls.Active ? TouchControls.Look.x : Input.GetAxis("Mouse X") * mouseSensitivity;
            float my = TouchControls.Active ? TouchControls.Look.y : Input.GetAxis("Mouse Y") * mouseSensitivity;

            transform.Rotate(Vector3.up * mx);
            pitch = Mathf.Clamp(pitch - my, -75f, 75f);

            if (cameraTransform != null)
            {
                Vector3 camPos = new Vector3(0f, 1.65f, 0f);
                if (shakeTimer > 0f)
                {
                    shakeTimer -= Time.deltaTime;
                    camPos += Random.insideUnitSphere * shakeIntensity;
                }
                cameraTransform.localPosition = camPos;
                cameraTransform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            }
        }

        private void HandleMovement()
        {
            float h = TouchControls.Active ? TouchControls.Move.x : Input.GetAxisRaw("Horizontal");
            float v = TouchControls.Active ? TouchControls.Move.y : Input.GetAxisRaw("Vertical");
            Vector3 move = transform.right * h + transform.forward * v;
            move.y = 0f;
            if (move.sqrMagnitude > 1f) move.Normalize();

            if ((Input.GetKeyDown(KeyCode.LeftShift) || TouchControls.Dash) && dashCooldownTimer <= 0f)
            {
                dashDir = move.sqrMagnitude > 0.01f ? move : transform.forward;
                dashDurationTimer = 0.18f;
                dashCooldownTimer = dashCooldown;
                invulnTimer = Mathf.Max(invulnTimer, 0.25f);
            }

            if ((Input.GetKeyDown(KeyCode.Space) || TouchControls.Jump) && isGrounded)
            {
                verticalVelocity = 7.5f;
                isGrounded = false;
            }

            Vector3 pos = transform.position;
            if (dashDurationTimer > 0f)
            {
                dashDurationTimer -= Time.deltaTime;
                pos += dashDir * (24f * Time.deltaTime);
            }
            else
            {
                float spd = GameData.GetMoveSpeed() * (IsBerserk ? 1.5f : 1f);
                pos += move * (spd * Time.deltaTime);
            }

            if (!isGrounded)
            {
                verticalVelocity -= 20f * Time.deltaTime;
                pos.y += verticalVelocity * Time.deltaTime;
                if (pos.y <= 0f)
                {
                    pos.y = 0f;
                    verticalVelocity = 0f;
                    isGrounded = true;
                }
            }

            pos.x = Mathf.Clamp(pos.x, -arenaHalfSize, arenaHalfSize);
            pos.z = Mathf.Clamp(pos.z, -arenaHalfSize, arenaHalfSize);
            transform.position = pos;

            if (move.sqrMagnitude > 0.05f && isGrounded)
                bobTimer += Time.deltaTime * (IsBerserk ? 15f : 10f);
            else
                bobTimer = 0f;
        }

        private void HandleSkills()
        {
            // Q: 360° Testere Fırtınası
            if ((Input.GetKeyDown(KeyCode.Q) || TouchControls.Spin) && SpinTimer <= 0f)
            {
                SpinTimer = SpinCooldown;
                spinAnimTimer = 0.55f;
                shakeTimer = 0.25f;
                shakeIntensity = 0.12f;

                if (swingVfxPrefab != null && cameraTransform != null)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        float ang = i * 90f;
                        Vector3 offset = Quaternion.Euler(0f, ang, 0f) * Vector3.forward * 1.6f;
                        Instantiate(swingVfxPrefab, transform.position + Vector3.up * 1.2f + offset, Quaternion.identity);
                    }
                }

                float radius = 6.5f + (GameData.DamageLevel - 1) * 0.3f;
                float dmg = GameData.GetDamage() * 2.6f * (IsBerserk ? 1.8f : 1f);
                EnemyController[] enemies = FindObjectsByType<EnemyController>(FindObjectsSortMode.None);
                foreach (var enemy in enemies)
                {
                    if (enemy.IsDead) continue;
                    float dist = Vector3.Distance(transform.position, enemy.transform.position);
                    if (dist <= radius)
                    {
                        enemy.TakeDamage(dmg);
                        if (impactVfxPrefab != null)
                            Instantiate(impactVfxPrefab, enemy.transform.position + Vector3.up * 1.1f, Quaternion.identity);
                    }
                }

                if (GameManager.Instance != null)
                    GameManager.Instance.ShowBanner("360° TESTERE FIRTINASI!", 1.4f);
            }

            // E: Delirmiş Mod
            if ((Input.GetKeyDown(KeyCode.E) || TouchControls.Berserk) && BerserkCooldownTimer <= 0f)
            {
                BerserkCooldownTimer = BerserkCooldown;
                BerserkActiveTimer = 6.0f;
                shakeTimer = 0.2f;
                shakeIntensity = 0.1f;

                if (GameManager.Instance != null)
                    GameManager.Instance.ShowBanner("DELİRMİŞ MOD AKTİF! (2x HASAR & HIZ)", 2.0f);
            }

            // C: Yardımcı Hırt Savar Çağır
            if ((Input.GetKeyDown(KeyCode.C) || TouchControls.Summon) && SummonTimer <= 0f)
            {
                SummonTimer = SummonCooldown;
                if (allyPrefab != null)
                {
                    Vector3 spawnPos = transform.position + transform.right * 1.8f + transform.forward * 1.2f;
                    spawnPos.y = 0f;
                    GameObject allyGo = Instantiate(allyPrefab, spawnPos, transform.rotation);
                    AllyController ally = allyGo.GetComponent<AllyController>();
                    if (ally != null) ally.Init(impactVfxPrefab);
                }

                if (GameManager.Instance != null)
                    GameManager.Instance.ShowBanner("YARDIMCI HIRT SAVAR ÇAĞRILDI!", 2.0f);
            }
        }

        private void HandleChainsawAttack()
        {
            if (attackTimer > 0f) attackTimer -= Time.deltaTime;

            bool attacking = TouchControls.Active ? TouchControls.Attack : Input.GetMouseButton(0);
            if (!attacking || attackTimer > 0f) return;

            float rateMult = IsBerserk ? 0.45f : 0.65f;
            attackTimer = Mathf.Max(0.08f, GameData.GetFireInterval() * rateMult);
            sawThrust = 0.22f;
            sawSwingAngle = Random.Range(-18f, 18f);

            if (swingVfxPrefab != null && cameraTransform != null)
            {
                Vector3 swingPos = cameraTransform.position + cameraTransform.forward * 1.15f + cameraTransform.right * 0.15f - cameraTransform.up * 0.1f;
                Instantiate(swingVfxPrefab, swingPos, Quaternion.identity);
            }

            float range = 4.6f + (GameData.DamageLevel - 1) * 0.25f;
            float dmg = GameData.GetDamage() * 1.35f * (IsBerserk ? 2.0f : 1f);
            Vector3 origin = transform.position + Vector3.up * 1.0f;
            Vector3 forward = cameraTransform != null ? cameraTransform.forward : transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.001f) forward = transform.forward;
            forward.Normalize();

            bool hitAny = false;
            EnemyController[] enemies = FindObjectsByType<EnemyController>(FindObjectsSortMode.None);
            foreach (var enemy in enemies)
            {
                if (enemy.IsDead) continue;
                Vector3 toEnemy = (enemy.transform.position + Vector3.up * 1.0f) - origin;
                Vector3 flatDir = new Vector3(toEnemy.x, 0f, toEnemy.z);
                float dist = flatDir.magnitude;

                if (dist <= range)
                {
                    float dot = dist < 0.5f ? 1f : Vector3.Dot(forward, flatDir.normalized);
                    if (dot > 0.25f)
                    {
                        enemy.TakeDamage(dmg);
                        hitAny = true;
                        if (impactVfxPrefab != null)
                            Instantiate(impactVfxPrefab, enemy.transform.position + Vector3.up * 1.1f, Quaternion.identity);
                    }
                }
            }

            if (hitAny)
            {
                shakeTimer = 0.09f;
                shakeIntensity = 0.05f;
            }
        }

        private void UpdateWeaponViewModel()
        {
            if (weaponViewModel == null) return;
            sawThrust = Mathf.Lerp(sawThrust, 0f, 14f * Time.deltaTime);
            sawSwingAngle = Mathf.Lerp(sawSwingAngle, 0f, 14f * Time.deltaTime);

            float bobX = Mathf.Cos(bobTimer) * 0.015f;
            float bobY = Mathf.Abs(Mathf.Sin(bobTimer)) * 0.02f;

            float vibAmount = (Input.GetMouseButton(0) || IsBerserk) ? 0.016f : 0.003f;
            Vector3 vib = new Vector3(Random.Range(-vibAmount, vibAmount), Random.Range(-vibAmount, vibAmount), 0f);

            weaponViewModel.localPosition = weaponBaseLocalPos + new Vector3(bobX, bobY, sawThrust) + vib;

            if (spinAnimTimer > 0f)
            {
                float spinAngle = (1f - (spinAnimTimer / 0.55f)) * 720f;
                weaponViewModel.localRotation = Quaternion.Euler(0f, spinAngle, 15f);
            }
            else
            {
                weaponViewModel.localRotation = Quaternion.Euler(0f, sawSwingAngle, sawSwingAngle * 0.7f);
            }
        }

        public void TakeDamage(float amount)
        {
            if (invulnTimer > 0f || GameManager.Instance == null || !GameManager.Instance.IsPlaying)
                return;

            CurrentHp = Mathf.Max(0f, CurrentHp - amount);
            invulnTimer = 0.65f;
            shakeTimer = 0.22f;
            shakeIntensity = 0.14f;

            if (CurrentHp <= 0f)
            {
                GameManager.Instance.TriggerGameOver();
            }
        }
    }
}
