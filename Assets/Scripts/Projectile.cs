using UnityEngine;

public class Projectile : MonoBehaviour
{
    [Header("Movimiento")]
    public float speed = 30f;
    public float lifetime = 5f;
    public bool useRigidbodyVelocity = true;

    [Header("Daño")]
    public int damage = 25;
    public string[] damageTags = { "Enemy", "Monster", "Target" };

    [Header("Impacto")]
    public AudioClip hitClip;
    public float hitVolume = 1f;
    public bool destroyOnAnyCollision = true;

    private bool hasHit;
    private Rigidbody cachedRigidbody;

    void Awake()
    {
        cachedRigidbody = GetComponent<Rigidbody>();
    }

    void Start()
    {
        Destroy(gameObject, lifetime);
    }

    public void Configure(float newSpeed)
    {
        speed = newSpeed;
    }

    public void Launch(Vector3 direction, float launchSpeed)
    {
        speed = launchSpeed;
        if (cachedRigidbody == null)
        {
            cachedRigidbody = GetComponent<Rigidbody>();
        }

        if (useRigidbodyVelocity && cachedRigidbody != null)
        {
            cachedRigidbody.isKinematic = false;
            cachedRigidbody.linearVelocity = direction.normalized * launchSpeed;
        }
        else
        {
            transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
        }
    }

    void Update()
    {
        if (hasHit)
        {
            return;
        }

        // Fallback para proyectiles sin Rigidbody o si se quiere movimiento por transform.
        if (!useRigidbodyVelocity || cachedRigidbody == null || cachedRigidbody.isKinematic)
        {
            transform.Translate(Vector3.forward * speed * Time.deltaTime, Space.Self);
        }
    }

    void OnCollisionEnter(Collision collision)
    {
        if (collision == null || collision.gameObject == null)
        {
            return;
        }

        HandleHit(collision.gameObject, collision.GetContact(0).point);
    }

    void OnTriggerEnter(Collider other)
    {
        if (other == null)
        {
            return;
        }

        HandleHit(other.gameObject, other.ClosestPoint(transform.position));
    }

    private void HandleHit(GameObject hitObject, Vector3 hitPoint)
    {
        if (hasHit || hitObject == null)
        {
            return;
        }

        // Evita chocar consigo mismo o con objetos hijos inesperados.
        if (hitObject == gameObject)
        {
            return;
        }

        bool damaged = TryApplyDamage(hitObject);

        if (hitClip != null)
        {
            AudioSource.PlayClipAtPoint(hitClip, hitPoint, hitVolume);
        }

        if (damaged || destroyOnAnyCollision || ShouldDamageByTag(hitObject))
        {
            hasHit = true;
            Destroy(gameObject);
        }
    }

    private bool TryApplyDamage(GameObject hitObject)
    {
        bool damaged = false;

        TargetHealth target = hitObject.GetComponent<TargetHealth>();
        if (target == null)
        {
            target = hitObject.GetComponentInParent<TargetHealth>();
        }
        if (target != null)
        {
            target.TakeDamage(damage);
            damaged = true;
        }

        Enemy enemy = hitObject.GetComponent<Enemy>();
        if (enemy == null)
        {
            enemy = hitObject.GetComponentInParent<Enemy>();
        }
        if (enemy != null)
        {
            enemy.TakeDamage(damage);
            damaged = true;
        }

        // Compatibilidad con scripts tipo bulletManager/Enemy por mensaje.
        if (!damaged && ShouldDamageByTag(hitObject))
        {
            hitObject.SendMessage("ApplyDamage", damage, SendMessageOptions.DontRequireReceiver);
            hitObject.SendMessage("TakeDamage", damage, SendMessageOptions.DontRequireReceiver);
            damaged = true;
        }

        return damaged;
    }

    private bool ShouldDamageByTag(GameObject hitObject)
    {
        if (damageTags == null)
        {
            return false;
        }

        for (int i = 0; i < damageTags.Length; i++)
        {
            string tag = damageTags[i];
            if (string.IsNullOrEmpty(tag))
            {
                continue;
            }

            try
            {
                if (hitObject.CompareTag(tag))
                {
                    return true;
                }
            }
            catch
            {
                // El tag puede no existir en el proyecto; ignoramos de forma segura.
            }
        }

        return false;
    }
}
