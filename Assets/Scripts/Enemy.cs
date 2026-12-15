using System.Collections;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Collider))]
public class Enemy : MonoBehaviour
{
    [Header("Vida")]
    public int health = 50;
    public Slider sliderHealth;
    public int scoreValue = 10;

    [Header("Animación / Combate")]
    public Animator animator;
    public string attackTriggerOrState = "Attack";
    public string dyingState = "Dying";
    public float attackCooldown = 2f;

    [Header("Daño recibido")]
    public string[] damagingTags = { "Bullet", "Weapon", "Projectile" };

    [Header("Audio")]
    public AudioClip deathClip;
    public float deathVolume = 1f;

    private bool isDead;
    private Coroutine attackRoutine;
    private Rigidbody cachedRigidbody;
    private Collider[] cachedColliders;

    void Awake()
    {
        cachedRigidbody = GetComponent<Rigidbody>();
        cachedColliders = GetComponentsInChildren<Collider>(true);
        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }
        SyncHealthUI();
    }

    void OnEnable()
    {
        // Ataque opcional: solo si existe Animator.
        if (animator != null && attackCooldown > 0f)
        {
            attackRoutine = StartCoroutine(AttackLoop());
        }
    }

    void OnDisable()
    {
        if (attackRoutine != null)
        {
            StopCoroutine(attackRoutine);
            attackRoutine = null;
        }
    }

    public void TakeDamage(int amount)
    {
        if (isDead || amount <= 0)
        {
            return;
        }

        health -= amount;
        SyncHealthUI();

        if (health <= 0)
        {
            Die();
        }
    }

    // Compatibilidad con SendMessage("ApplyDamage", amount)
    public void ApplyDamage(int amount)
    {
        TakeDamage(amount);
    }

    void OnCollisionEnter(Collision collision)
    {
        if (isDead || collision == null || collision.gameObject == null)
        {
            return;
        }

        GameObject other = collision.gameObject;

        // Caso 1: bala/proyectil con componente Projectile (flujo actual del proyecto).
        Projectile projectile = other.GetComponent<Projectile>();
        if (projectile == null)
        {
            projectile = other.GetComponentInParent<Projectile>();
        }
        if (projectile != null)
        {
            TakeDamage(projectile.damage);
            return;
        }

        // Caso 2: compatibilidad por tag (Weapon/Bullet/Projectile).
        if (IsDamagingTag(other))
        {
            TakeDamage(25);
        }
    }

    private bool IsDamagingTag(GameObject other)
    {
        if (damagingTags == null)
        {
            return false;
        }

        for (int i = 0; i < damagingTags.Length; i++)
        {
            string tag = damagingTags[i];
            if (string.IsNullOrEmpty(tag))
            {
                continue;
            }

            try
            {
                if (other.CompareTag(tag))
                {
                    return true;
                }
            }
            catch
            {
                // Tag no definido en el proyecto.
            }
        }

        return false;
    }

    private IEnumerator AttackLoop()
    {
        while (!isDead)
        {
            yield return new WaitForSeconds(attackCooldown);
            if (isDead || animator == null)
            {
                yield break;
            }

            // Usa Play para compatibilidad con el script de referencia.
            animator.Play(attackTriggerOrState, 0, 0f);
        }
    }

    // Hook opcional para animaciones/eventos.
    public void ShootStone()
    {
        // Intencionalmente vacío: conectar desde animación/evento si el proyecto lo usa.
    }

    private void SyncHealthUI()
    {
        if (sliderHealth != null)
        {
            sliderHealth.maxValue = Mathf.Max(sliderHealth.maxValue, health);
            sliderHealth.value = Mathf.Max(0, health);
        }
    }

    private void Die()
    {
        if (isDead)
        {
            return;
        }

        isDead = true;

        if (attackRoutine != null)
        {
            StopCoroutine(attackRoutine);
            attackRoutine = null;
        }

        if (ScoreManager.Instance != null)
        {
            ScoreManager.Instance.AddScore(scoreValue);
        }

        if (deathClip != null)
        {
            AudioSource.PlayClipAtPoint(deathClip, transform.position, deathVolume);
        }

        if (cachedRigidbody != null)
        {
            cachedRigidbody.isKinematic = true;
            cachedRigidbody.linearVelocity = Vector3.zero;
            cachedRigidbody.angularVelocity = Vector3.zero;
        }

        if (cachedColliders != null)
        {
            for (int i = 0; i < cachedColliders.Length; i++)
            {
                if (cachedColliders[i] != null)
                {
                    cachedColliders[i].enabled = false;
                }
            }
        }

        if (animator != null && !string.IsNullOrEmpty(dyingState))
        {
            animator.Play(dyingState, 0, 0f);
            Destroy(gameObject, 2f);
        }
        else
        {
            Destroy(gameObject);
        }
    }
}
