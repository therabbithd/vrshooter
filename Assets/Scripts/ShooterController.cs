using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;

public class ShooterController : MonoBehaviour
{
    public GameObject projectilePrefab;
    public Transform muzzle;
    public InputActionReference selectAction;
    public AudioClip shootClip;
    public float hapticAmplitude = 0.5f;
    public float hapticDuration = 0.1f;

    private AudioSource audioSource;
    private UnityEngine.XR.Interaction.Toolkit.Interactors.XRBaseInputInteractor interactor;

    void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.spatialBlend = 1f;
            audioSource.playOnAwake = false;
        }

        interactor = GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactors.XRBaseInputInteractor>();
    }

    void OnEnable()
    {
        if (selectAction != null)
        {
            selectAction.action.Enable();
            selectAction.action.performed += OnSelectPerformed;
        }
    }

    void OnDisable()
    {
        if (selectAction != null)
        {
            selectAction.action.performed -= OnSelectPerformed;
            selectAction.action.Disable();
        }
    }

    void OnSelectPerformed(InputAction.CallbackContext context)
    {
        Shoot();
    }

    public void Shoot()
    {
        if (projectilePrefab != null && muzzle != null)
        {
            Instantiate(projectilePrefab, muzzle.position, muzzle.rotation);

            if (shootClip != null && audioSource != null)
            {
                audioSource.PlayOneShot(shootClip);
            }

            if (interactor != null)
            {
                interactor.SendHapticImpulse(hapticAmplitude, hapticDuration);
            }
        }
    }
}
