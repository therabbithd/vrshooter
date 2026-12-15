using UnityEngine;

public class MonsterMovement : MonoBehaviour
{
    public float speed = 2f;
    public float range = 3f;
    public float verticalRange = 1f;
    public bool animateVertical = true;
    public Animator animator;
    private Vector3 startPos;

    void Start()
    {
        startPos = transform.position;
        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }
    }

    void Update()
    {
        float horizontal = Mathf.Sin(Time.time * speed) * range;
        float vertical = animateVertical ? Mathf.Sin(Time.time * speed * 1.5f) * verticalRange : 0f;
        transform.position = startPos + new Vector3(horizontal, vertical, 0);

        if (animator != null)
        {
            float moveSpeed = Mathf.Abs(Mathf.Cos(Time.time * speed) * speed * range);
            animator.SetFloat("Speed", moveSpeed);
        }
    }
}
