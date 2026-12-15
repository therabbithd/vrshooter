using UnityEngine;

public class TargetHealth : MonoBehaviour
{
    public int health = 50;
    public int scoreValue = 10;
    public AudioClip deathClip;
    public float deathVolume = 1f;

    public void TakeDamage(int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        // Delegar al componente Enemy si existe (flujo nuevo, más completo).
        Enemy enemy = GetComponent<Enemy>();
        if (enemy != null)
        {
            enemy.TakeDamage(amount);
            return;
        }

        health -= amount;
        if (health <= 0)
        {
            Die();
        }
    }

    // Compatibilidad con SendMessage("ApplyDamage")
    public void ApplyDamage(int amount)
    {
        TakeDamage(amount);
    }

    void Die()
    {
        if (ScoreManager.Instance != null)
        {
            ScoreManager.Instance.AddScore(scoreValue);
        }

        if (deathClip != null)
        {
            AudioSource.PlayClipAtPoint(deathClip, transform.position, deathVolume);
        }

        Destroy(gameObject);
    }
}
