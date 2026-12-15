using UnityEngine;

// Compatibilidad con el nombre usado en scripts de referencia (bulletManager).
public class bulletManager : MonoBehaviour
{
    [Header("Daño")]
    public int damage = 25;
    public string[] targetTags = { "Enemy", "Monster", "Target" };
    public bool destroyOnHit = true;

    [Header("Compatibilidad")]
    public bool disableIfProjectileExists = true;

    private bool hasHit;

    void Awake()
    {
        // Si el proyectil ya usa el script Projectile (recomendado), evitamos doble daño.
        if (disableIfProjectileExists && GetComponent<Projectile>() != null)
        {
            enabled = false;
        }
    }

    void OnCollisionEnter(Collision collision)
    {
        if (!enabled || hasHit || collision == null || collision.gameObject == null)
        {
            return;
        }

        GameObject obj = collision.gameObject;
        bool isTarget = IsTarget(obj);

        Enemy enemy = obj.GetComponent<Enemy>();
        if (enemy == null) enemy = obj.GetComponentInParent<Enemy>();
        if (enemy != null)
        {
            enemy.TakeDamage(damage);
            isTarget = true;
        }

        TargetHealth target = obj.GetComponent<TargetHealth>();
        if (target == null) target = obj.GetComponentInParent<TargetHealth>();
        if (target != null)
        {
            target.TakeDamage(damage);
            isTarget = true;
        }

        if (isTarget && destroyOnHit)
        {
            hasHit = true;
            Destroy(gameObject);
        }
    }

    private bool IsTarget(GameObject obj)
    {
        if (targetTags == null) return false;
        for (int i = 0; i < targetTags.Length; i++)
        {
            string tag = targetTags[i];
            if (string.IsNullOrEmpty(tag)) continue;
            try
            {
                if (obj.CompareTag(tag)) return true;
            }
            catch { }
        }
        return false;
    }
}
