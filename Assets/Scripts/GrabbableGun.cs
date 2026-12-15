using UnityEngine;

/// <summary>
/// Sincroniza el estado de la pistola agarrable con el disparo y el visual del mando.
/// - Al agarrar: oculta el visual del mando de la mano que la coge y habilita el disparo.
/// - Al soltar: restaura el visual del mando y deshabilita el disparo (opcional).
/// - Alinea la pistola hacia adelante al agarrar (configurable).
/// Compatible con OVRGrabber/OVRGrabbable (Meta XR).
/// </summary>
[DisallowMultipleComponent]
public class GrabbableGun : MonoBehaviour
{
    [Header("Referencias")]
    public OVRGrabbable grabbable;
    public ShooterController shooter;
    public GameObject rightControllerVisual;
    public GameObject leftControllerVisual;
    [Tooltip("Transform que define la direccion de disparo (normalmente el muzzle). Si es null se usa este transform.")]
    public Transform aimTransform;

    [Header("Comportamiento")]
    public bool disableShootingWhenNotGrabbed = true;
    public bool hideControllerWhenGrabbed = true;
    public bool restoreControllerOnRelease = true;

    [Header("Alineacion al agarrar")]
    [Tooltip("Al agarrar, orienta la pistola para que apunte hacia adelante del mando/punto de agarre.")]
    [SerializeField] private bool alignForwardOnGrab = true;
    [Tooltip("Offset local de rotacion (Euler) aplicado tras alinear hacia adelante. Ajustable en Inspector.")]
    [SerializeField] private Vector3 grabRotationOffsetEuler = Vector3.zero;
    [Tooltip("Si es true, usa el forward del anchor/mano que agarra. Si es false, usa world Vector3.forward.")]
    [SerializeField] private bool useControllerForward = true;

    private bool wasGrabbed;
    private OVRGrabber currentGrabber;
    private bool pendingAlign;

    void Awake()
    {
        if (grabbable == null) grabbable = GetComponent<OVRGrabbable>();
        if (shooter == null) shooter = GetComponent<ShooterController>();

        // Auto-resolver visuales de mando si no están asignados.
        if (rightControllerVisual == null)
            rightControllerVisual = FindByPath("[BuildingBlock] Camera Rig/[BuildingBlock] OVRComprehensiveInteractionRig/OVRControllerVisualRight");
        if (leftControllerVisual == null)
            leftControllerVisual = FindByPath("[BuildingBlock] Camera Rig/[BuildingBlock] OVRComprehensiveInteractionRig/OVRControllerVisualLeft");
    }

    void Start()
    {
        SyncState(force: true);
    }

    void Update()
    {
        SyncState(force: false);
    }

    private void SyncState(bool force)
    {
        bool grabbed = grabbable != null && grabbable.isGrabbed;
        OVRGrabber grabber = grabbed && grabbable != null ? grabbable.grabbedBy : null;

        if (!force && grabbed == wasGrabbed && grabber == currentGrabber)
        {
            return;
        }

        bool justGrabbed = grabbed && !wasGrabbed;
        wasGrabbed = grabbed;
        currentGrabber = grabber;

        if (shooter != null)
        {
            shooter.SetHeld(grabbed);
            if (grabbed && grabber != null)
            {
                shooter.SetController(GetGrabberController(grabber));
            }
        }

        if (justGrabbed)
        {
            // Alinear en LateUpdate para aplicar despues de que OVRGrabber posicione el objeto.
            pendingAlign = true;
        }

        if (!hideControllerWhenGrabbed)
        {
            return;
        }

        if (grabbed)
        {
            // Oculta solo el mando de la mano que agarra.
            bool right = IsRight(grabber);
            bool left = IsLeft(grabber);
            if (right && rightControllerVisual != null) rightControllerVisual.SetActive(false);
            if (left && leftControllerVisual != null) leftControllerVisual.SetActive(false);
            // Si no podemos determinar, ocultamos el derecho (pistola por defecto).
            if (!right && !left && rightControllerVisual != null) rightControllerVisual.SetActive(false);
        }
        else if (restoreControllerOnRelease)
        {
            if (rightControllerVisual != null) rightControllerVisual.SetActive(true);
            if (leftControllerVisual != null) leftControllerVisual.SetActive(true);
        }
    }

    void LateUpdate()
    {
        if (!pendingAlign) return;
        pendingAlign = false;
        if (grabbable == null || !grabbable.isGrabbed) return;
        AlignToForward(grabbable.grabbedBy);
    }

    private void AlignToForward(OVRGrabber grabber)
    {
        if (!alignForwardOnGrab) return;

        Transform aim = aimTransform != null ? aimTransform : (shooter != null && shooter.muzzle != null ? shooter.muzzle : transform);
        Transform source = (useControllerForward && grabber != null) ? grabber.transform : null;

        Vector3 forward = source != null ? source.forward : Vector3.forward;
        if (forward.sqrMagnitude < 0.0001f) forward = Vector3.forward;
        forward.Normalize();
        Vector3 up = source != null ? source.up : Vector3.up;
        if (up.sqrMagnitude < 0.0001f || Mathf.Abs(Vector3.Dot(forward, up.normalized)) > 0.98f) up = Vector3.up;
        up.Normalize();

        Quaternion targetWorld = Quaternion.LookRotation(forward, up) * Quaternion.Euler(grabRotationOffsetEuler);
        // Rotar el root para que el muzzle/aim apunte exactamente hacia adelante.
        Quaternion delta = targetWorld * Quaternion.Inverse(aim.rotation);
        transform.rotation = delta * transform.rotation;
    }

    private static OVRInput.Controller GetGrabberController(OVRGrabber grabber)
    {
        // OVRGrabber expone m_controller como campo serializado; usamos nombre para inferir.
        if (grabber == null) return OVRInput.Controller.RTouch;
        string n = grabber.name.ToLowerInvariant();
        if (n.Contains("left")) return OVRInput.Controller.LTouch;
        if (n.Contains("right")) return OVRInput.Controller.RTouch;
        // Fallback: intentar por campo privado
        var f = typeof(OVRGrabber).GetField("m_controller", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        if (f != null)
        {
            object v = f.GetValue(grabber);
            if (v is OVRInput.Controller c) return c;
        }
        return OVRInput.Controller.RTouch;
    }

    private static bool IsRight(OVRGrabber grabber)
    {
        if (grabber == null) return false;
        var c = GetGrabberController(grabber);
        return c == OVRInput.Controller.RTouch || c == OVRInput.Controller.RHand || grabber.name.ToLowerInvariant().Contains("right");
    }

    private static bool IsLeft(OVRGrabber grabber)
    {
        if (grabber == null) return false;
        var c = GetGrabberController(grabber);
        return c == OVRInput.Controller.LTouch || c == OVRInput.Controller.LHand || grabber.name.ToLowerInvariant().Contains("left");
    }

    private static GameObject FindByPath(string path)
    {
        if (string.IsNullOrEmpty(path)) return null;
        // GameObject.Find no soporta paths completos con '/'; resolvemos manualmente.
        string[] parts = path.Split('/');
        if (parts.Length == 0) return null;
        GameObject root = GameObject.Find(parts[0]);
        if (root == null) return null;
        Transform current = root.transform;
        for (int i = 1; i < parts.Length; i++)
        {
            Transform child = current.Find(parts[i]);
            if (child == null) return null;
            current = child;
        }
        return current.gameObject;
    }

    void OnDisable()
    {
        // Seguridad: no dejar el mando oculto si este componente se desactiva.
        if (restoreControllerOnRelease)
        {
            if (rightControllerVisual != null) rightControllerVisual.SetActive(true);
            if (leftControllerVisual != null) leftControllerVisual.SetActive(true);
        }
    }
}
