using UnityEngine;

public class TargetHealth : MonoBehaviour
{
    public int health = 50;
    public int scoreValue = 10;
    public AudioClip deathClip;
    public float deathVolume = 1f;

    public void TakeDamage(int amount)
    {
        health -= amount;
        if (health <= 0)
        {
            Die();
        }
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
