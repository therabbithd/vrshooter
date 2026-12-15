using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;

public class ShooterController : MonoBehaviour
{
    [Header("Disparo")]
    public GameObject projectilePrefab;
    public Transform muzzle;
    public float shootForce = 20f;

    [Header("Input (XRIT / Input System)")]
    public InputActionReference selectAction;

    [Header("Input (OVRInput)")]
    public bool useOVRInput = true;
    public OVRInput.Button fireButton = OVRInput.Button.SecondaryIndexTrigger;
    public OVRInput.Controller controller = OVRInput.Controller.RTouch;
    public bool requireHandTrigger = false;

    [Header("Agarre")]
    [Tooltip("Si esta activo, solo dispara cuando la pistola esta agarrada (controlado por GrabbableGun).")]
    public bool requireGrabbedToShoot = false;
    [Tooltip("Tiempo tras agarrar/soltar en el que se ignora el disparo para evitar gatillo atascado/fantasma.")]
    [SerializeField] private float fireCooldownAfterGrab = 0.15f;

    [Header("Feedback")]
    public AudioClip shootClip;
    public float hapticAmplitude = 0.5f;
    public float hapticDuration = 0.1f;

    private AudioSource audioSource;
    private UnityEngine.XR.Interaction.Toolkit.Interactors.XRBaseInputInteractor interactor;
    private bool isHeld;
    private float ignoreFireUntilTime;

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
        if (selectAction != null && selectAction.action != null)
        {
            selectAction.action.Enable();
            selectAction.action.performed += OnSelectPerformed;
        }
    }

    void OnDisable()
    {
        if (selectAction != null && selectAction.action != null)
        {
            selectAction.action.performed -= OnSelectPerformed;
            selectAction.action.Disable();
        }
    }

    void Update()
    {
        if (!useOVRInput)
        {
            return;
        }

        if (requireGrabbedToShoot && !isHeld)
        {
            return;
        }

        if (Time.time < ignoreFireUntilTime)
        {
            return;
        }

        // Solo dispara por flanco (GetDown). No usar Get() para evitar disparo continuo/bloqueado.
        bool triggerPressed = OVRInput.GetDown(fireButton, controller);
        bool handOk = !requireHandTrigger || OVRInput.Get(OVRInput.Button.SecondaryHandTrigger, controller);
        if (triggerPressed && handOk)
        {
            Shoot();
        }
    }

    void OnSelectPerformed(InputAction.CallbackContext context)
    {
        if (requireGrabbedToShoot && !isHeld)
        {
            return;
        }
        if (Time.time < ignoreFireUntilTime)
        {
            return;
        }
        Shoot();
    }

    public void SetHeld(bool held)
    {
        bool changed = isHeld != held;
        isHeld = held;
        if (changed)
        {
            // Evita que el mismo input de agarre o un estado residual dispare/bloquee el gatillo.
            ignoreFireUntilTime = Time.time + Mathf.Max(0f, fireCooldownAfterGrab);
        }
    }

    public void SetController(OVRInput.Controller newController)
    {
        controller = newController;
    }

    public void Shoot()
    {
        if (projectilePrefab == null || muzzle == null)
        {
            Debug.LogWarning("ShooterController: falta projectilePrefab o muzzle.", this);
            return;
        }

        GameObject projectile = Instantiate(projectilePrefab, muzzle.position, muzzle.rotation);
        if (projectile == null)
        {
            return;
        }

        // Evita que la bala colisione inmediatamente con la propia pistola/mano.
        Collider projectileCollider = projectile.GetComponent<Collider>();
        if (projectileCollider != null)
        {
            Collider[] ownColliders = GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < ownColliders.Length; i++)
            {
                Collider own = ownColliders[i];
                if (own != null && own.enabled)
                {
                    Physics.IgnoreCollision(projectileCollider, own, true);
                }
            }
        }

        // Si el prefab estaba desactivado en escena (plantilla), lo activamos al disparar.
        if (!projectile.activeSelf)
        {
            projectile.SetActive(true);
        }

        Rigidbody rb = projectile.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = false;
            rb.useGravity = false;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.AddForce(muzzle.forward * shootForce, ForceMode.Impulse);
        }

        Projectile projectileComponent = projectile.GetComponent<Projectile>();
        if (projectileComponent != null)
        {
            projectileComponent.Configure(shootForce);
        }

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
