using UnityEngine;

public class Projectile : MonoBehaviour
{
    public float speed = 30f;
    public float lifetime = 3f;
    public int damage = 25;
    public AudioClip hitClip;
    public float hitVolume = 1f;

    void Start()
    {
        Destroy(gameObject, lifetime);
    }

    void Update()
    {
        transform.Translate(Vector3.forward * speed * Time.deltaTime);
    }

    void OnCollisionEnter(Collision collision)
    {
        TargetHealth target = collision.gameObject.GetComponent<TargetHealth>();
        if (target != null)
        {
            target.TakeDamage(damage);
        }

        if (hitClip != null)
        {
            AudioSource.PlayClipAtPoint(hitClip, transform.position, hitVolume);
        }

        Destroy(gameObject);
    }
}
