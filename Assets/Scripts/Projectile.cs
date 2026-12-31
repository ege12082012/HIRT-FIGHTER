using UnityEngine;

namespace HirtAvcisi
{
    public class Projectile : MonoBehaviour
    {
        public float speed = 34f;
        public float damage = 20f;
        public float lifetime = 2.0f;
        public int pierce = 1;

        private Vector3 moveDir;
        private float timer;

        public void Init(Vector3 direction, float dmg, int pierceCount = 1)
        {
            moveDir = direction.normalized;
            damage = dmg;
            pierce = pierceCount;
            timer = lifetime;
        }

        private void Update()
        {
            transform.position += moveDir * (speed * Time.deltaTime);
            transform.Rotate(0f, 900f * Time.deltaTime, 0f, Space.Self);

            timer -= Time.deltaTime;
            if (timer <= 0f)
            {
                Destroy(gameObject);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            EnemyController enemy = other.GetComponentInParent<EnemyController>();
            if (enemy != null && !enemy.IsDead)
            {
                enemy.TakeDamage(damage);
                pierce--;
                if (pierce <= 0)
                {
                    Destroy(gameObject);
                }
            }
        }
    }
}
