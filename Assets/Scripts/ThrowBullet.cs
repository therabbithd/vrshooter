using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class ThrowBullet : MonoBehaviour
{
    [Header("Prefab / Spawn")]
    public GameObject bulletPrefab;
    public Transform spawnPoint; // opcional: si es null usa la posición de la esfera

    [Header("Lanzamiento (OVRInput)")]
    public bool useOVRInput = true;
    public OVRInput.Controller controller = OVRInput.Controller.RTouch;
    public OVRInput.Button throwButton = OVRInput.Button.SecondaryHandTrigger;
    public float limitThrow = 1.2f;
    public float minForwardDot = 0.2f;
    public float latency = 0.15f;
    public bool disableWhenOVRGrabbable = true;

    [Header("Física")]
    public float velocityMultiplier = 1.0f;
    public float angularVelocityMultiplier = 1.0f;
    public bool applyImpulseToSpawnedObject = true;
    public ForceMode forceMode = ForceMode.VelocityChange;

    [Header("Feedback opcional")]
    public AudioSource audioSource;
    public AudioClip throwClip;
    [Tooltip("Opcional: componente HapticClipPlayer (Oculus.Haptics) si está instalado.")]
    public Component hapticPlayerComponent;
    [Tooltip("Opcional: asset HapticClip (Oculus.Haptics) si está instalado.")]
    public Object hapticClipAsset;

    private Rigidbody cachedRigidbody;
    private float nextAllowedThrowTime;

    void Awake()
    {
        cachedRigidbody = GetComponent<Rigidbody>();
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }
    }

    void Update()
    {
        if (!useOVRInput)
        {
            return;
        }

        // Si se usa OVRGrabber/OVRGrabbable, el agarre/soltado lo gestiona ese sistema.
        if (disableWhenOVRGrabbable && GetComponent<OVRGrabbable>() != null)
        {
            return;
        }

        // Seguimiento manual básico (útil si el objeto no está agarrado por XRIT).
        // Si el proyecto usa XR Grab Interactable, se puede dejar este script solo para disparo al soltar.
        bool isHolding = OVRInput.Get(throwButton, controller);
        if (isHolding)
        {
            Vector3 controllerPos = OVRInput.GetLocalControllerPosition(controller);
            Quaternion controllerRot = OVRInput.GetLocalControllerRotation(controller);
            transform.position = controllerPos;
            transform.rotation = controllerRot;
        }

        Vector3 controllerVelocity = OVRInput.GetLocalControllerVelocity(controller);
        Vector3 controllerAngularVelocity = OVRInput.GetLocalControllerAngularVelocity(controller);
        Vector3 localForward = transform.forward;

        bool released = OVRInput.GetUp(throwButton, controller);
        bool speedOk = controllerVelocity.magnitude >= limitThrow;
        float dot = controllerVelocity.sqrMagnitude > 0.0001f ? Vector3.Dot(controllerVelocity.normalized, localForward) : -1f;
        bool directionOk = dot >= minForwardDot;
        bool cooldownOk = Time.time >= nextAllowedThrowTime;

        if (released && speedOk && directionOk && cooldownOk)
        {
            Throw(controllerVelocity, controllerAngularVelocity);
        }
    }

    public void Throw(Vector3 controllerVelocity, Vector3 controllerAngularVelocity)
    {
        nextAllowedThrowTime = Time.time + latency;

        if (bulletPrefab == null)
        {
            Debug.LogWarning("ThrowBullet: bulletPrefab no asignado.", this);
            return;
        }

        Transform origin = spawnPoint != null ? spawnPoint : transform;
        GameObject instance = Instantiate(bulletPrefab, origin.position, origin.rotation);
        if (instance == null)
        {
            return;
        }

        if (!instance.activeSelf)
        {
            instance.SetActive(true);
        }

        Rigidbody rb = instance.GetComponent<Rigidbody>();
        if (rb == null)
        {
            rb = instance.AddComponent<Rigidbody>();
        }

        rb.isKinematic = false;
        rb.useGravity = true;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        if (applyImpulseToSpawnedObject)
        {
            Vector3 throwVelocity = controllerVelocity * velocityMultiplier;
            rb.linearVelocity = throwVelocity;
            rb.angularVelocity = controllerAngularVelocity * angularVelocityMultiplier;
            rb.AddForce(throwVelocity, forceMode);
        }

        PlayFeedback();
    }

    // Método útil para conectar desde XR Interaction Toolkit (Select Exited / OnReleased).
    public void ThrowFromCurrentState()
    {
        Vector3 velocity = OVRInput.GetLocalControllerVelocity(controller);
        Vector3 angularVelocity = OVRInput.GetLocalControllerAngularVelocity(controller);
        if (velocity.sqrMagnitude < 0.0001f && cachedRigidbody != null)
        {
            velocity = cachedRigidbody.linearVelocity;
            angularVelocity = cachedRigidbody.angularVelocity;
        }
        Throw(velocity, angularVelocity);
    }

    private void PlayFeedback()
    {
        if (audioSource != null && throwClip != null)
        {
            audioSource.PlayOneShot(throwClip);
        }

        // Haptics opcional por reflexión (evita dependencia dura de Oculus.Haptics).
        try
        {
            if (hapticPlayerComponent == null || hapticClipAsset == null)
            {
                return;
            }

            var playerType = hapticPlayerComponent.GetType();
            var clipProperty = playerType.GetProperty("clip");
            if (clipProperty != null && clipProperty.CanWrite)
            {
                clipProperty.SetValue(hapticPlayerComponent, hapticClipAsset, null);
            }

            var playMethod = playerType.GetMethod("Play", new System.Type[] { });
            if (playMethod != null)
            {
                playMethod.Invoke(hapticPlayerComponent, null);
                return;
            }

            // Algunas APIs usan Play(Controller).
            var methods = playerType.GetMethods();
            for (int i = 0; i < methods.Length; i++)
            {
                if (methods[i].Name != "Play") continue;
                var parameters = methods[i].GetParameters();
                if (parameters.Length == 1)
                {
                    object arg = null;
                    var pType = parameters[0].ParameterType;
                    if (pType.IsEnum)
                    {
                        string name = (controller == OVRInput.Controller.LTouch || controller == OVRInput.Controller.LHand) ? "Left" : "Right";
                        try { arg = System.Enum.Parse(pType, name); } catch { arg = null; }
                    }
                    if (arg != null)
                    {
                        methods[i].Invoke(hapticPlayerComponent, new object[] { arg });
                        return;
                    }
                }
            }
        }
        catch
        {
            // Evita romper el lanzamiento si no hay runtime háptico disponible.
        }
    }
}

