using UnityEngine;

/// <summary>
/// Permite alternar el agarre (toggle) sin mantener pulsado el boton.
/// Se coloca en el mismo GameObject que OVRGrabber.
/// Usa reflexion para invocar GrabBegin/GrabEnd de OVRGrabber (metodos protegidos).
/// </summary>
[DisallowMultipleComponent]
public class HandGrabToggle : MonoBehaviour
{
    [Header("Modo de agarre")]
    [SerializeField] private bool toggleGrab = true;
    [Tooltip("Boton de agarre (por defecto: Hand Trigger del mando de este OVRGrabber).")]
    [SerializeField] private OVRInput.Button grabButton = OVRInput.Button.PrimaryHandTrigger;
    [Tooltip("Permite soltar la pistola con un boton (por defecto: A / Button.One).")]
    [SerializeField] private bool enableReleaseButton = true;
    [Tooltip("Boton para soltar (A = One en mando derecho).")]
    [SerializeField] private OVRInput.Button releaseButton = OVRInput.Button.One;
    [SerializeField] private OVRInput.Controller controller = OVRInput.Controller.None;

    [Header("Depuracion")]
    [SerializeField] private bool logStateChanges = false;

    private OVRGrabber grabber;
    private bool latched;
    private System.Reflection.MethodInfo grabBeginMethod;
    private System.Reflection.MethodInfo grabEndMethod;
    private System.Reflection.FieldInfo grabbedObjField;

    void Awake()
    {
        grabber = GetComponent<OVRGrabber>();
        CacheReflection();

        if (controller == OVRInput.Controller.None && grabber != null)
        {
            // Inferir desde el nombre/campo del grabber
            var f = typeof(OVRGrabber).GetField("m_controller", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            if (f != null)
            {
                object v = f.GetValue(grabber);
                if (v is OVRInput.Controller c) controller = c;
            }
            if (controller == OVRInput.Controller.None)
            {
                string n = gameObject.name.ToLowerInvariant();
                if (n.Contains("left")) controller = OVRInput.Controller.LTouch;
                else controller = OVRInput.Controller.RTouch;
            }
        }
    }

    void OnEnable()
    {
        ApplyMode();
    }

    void Update()
    {
        if (grabber == null) return;
        ApplyMode();

        bool hasObject = GetGrabbedObject() != null;

        if (!toggleGrab)
        {
            // Modo por defecto de OVRGrabber (mantener). Sincroniza latch por si se cambia en runtime.
            latched = hasObject;
            // Aun en modo mantener, permitir soltar con A si esta configurado.
            if (enableReleaseButton && hasObject && OVRInput.GetDown(releaseButton, controller))
            {
                ForceRelease("releaseButton");
            }
            return;
        }

        // Soltar con boton A (o el configurado) - solo cuando hay objeto agarrado.
        if (enableReleaseButton && hasObject && OVRInput.GetDown(releaseButton, controller))
        {
            ForceRelease("releaseButton");
            return;
        }

        bool pressed = OVRInput.GetDown(grabButton, controller);
        if (!pressed) return;

        if (!latched && !hasObject)
        {
            InvokeGrabBegin();
            latched = GetGrabbedObject() != null;
            if (logStateChanges) Debug.Log($"[HandGrabToggle] GrabBegin on {name} latched={latched}", this);
        }
        else
        {
            ForceRelease("toggleGrabButton");
        }
    }

    private void ForceRelease(string reason)
    {
        // Solo suelta si realmente hay algo (evita llamadas redundantes), pero siempre limpia latch.
        if (GetGrabbedObject() != null)
        {
            InvokeGrabEnd();
            // GrabEnd desactiva/activa volumenes y limpia candidatos; si la mano sigue
            // dentro del collider, OnTriggerEnter no se dispara de nuevo. Refrescamos.
            RefreshGrabCandidates();
        }
        latched = false;
        if (logStateChanges) Debug.Log($"[HandGrabToggle] Release ({reason}) on {name}", this);
    }

    private void RefreshGrabCandidates()
    {
        if (grabber == null) return;
        var t = typeof(OVRGrabber);
        var volsField = t.GetField("m_grabVolumes", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        var candField = t.GetField("m_grabCandidates", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        if (volsField == null || candField == null) return;

        var vols = volsField.GetValue(grabber) as Collider[];
        var cands = candField.GetValue(grabber) as System.Collections.Generic.Dictionary<OVRGrabbable, int>;
        if (vols == null || cands == null) return;

        for (int i = 0; i < vols.Length; i++)
        {
            Collider v = vols[i];
            if (v == null || !v.enabled || !v.gameObject.activeInHierarchy) continue;

            Collider[] hits = null;
            SphereCollider sc = v as SphereCollider;
            if (sc != null)
            {
                Vector3 center = v.transform.TransformPoint(sc.center);
                float scale = Mathf.Max(Mathf.Abs(v.transform.lossyScale.x), Mathf.Max(Mathf.Abs(v.transform.lossyScale.y), Mathf.Abs(v.transform.lossyScale.z)));
                hits = Physics.OverlapSphere(center, sc.radius * scale, ~0, QueryTriggerInteraction.Collide);
            }
            else
            {
                BoxCollider bc = v as BoxCollider;
                if (bc != null)
                {
                    Vector3 center = v.transform.TransformPoint(bc.center);
                    Vector3 half = Vector3.Scale(bc.size * 0.5f, v.transform.lossyScale);
                    hits = Physics.OverlapBox(center, half, v.transform.rotation, ~0, QueryTriggerInteraction.Collide);
                }
            }

            if (hits == null) continue;
            for (int h = 0; h < hits.Length; h++)
            {
                Collider hit = hits[h];
                if (hit == null) continue;
                OVRGrabbable g = hit.GetComponent<OVRGrabbable>() ?? hit.GetComponentInParent<OVRGrabbable>();
                if (g == null) continue;
                int refCount = 0;
                cands.TryGetValue(g, out refCount);
                cands[g] = refCount + 1;
            }
        }
    }

    private void ApplyMode()
    {
        if (grabber == null) return;
        if (toggleGrab)
        {
            // Desactiva el agarre por umbral interno de OVRGrabber para evitar conflicto.
            grabber.grabBegin = float.PositiveInfinity;
            grabber.grabEnd = float.NegativeInfinity;
        }
        else
        {
            // Valores por defecto de OVRGrabber.
            if (float.IsInfinity(grabber.grabBegin)) grabber.grabBegin = 0.55f;
            if (float.IsInfinity(grabber.grabEnd) || grabber.grabEnd < 0f) grabber.grabEnd = 0.35f;
        }
    }

    private void CacheReflection()
    {
        if (grabber == null) return;
        var t = typeof(OVRGrabber);
        grabBeginMethod = t.GetMethod("GrabBegin", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        grabEndMethod = t.GetMethod("GrabEnd", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        grabbedObjField = t.GetField("m_grabbedObj", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
    }

    private object GetGrabbedObject()
    {
        if (grabber == null) return null;
        if (grabbedObjField == null) CacheReflection();
        return grabbedObjField != null ? grabbedObjField.GetValue(grabber) : null;
    }

    private void InvokeGrabBegin()
    {
        if (grabBeginMethod == null) CacheReflection();
        if (grabBeginMethod != null) grabBeginMethod.Invoke(grabber, null);
    }

    private void InvokeGrabEnd()
    {
        if (grabEndMethod == null) CacheReflection();
        if (grabEndMethod != null) grabEndMethod.Invoke(grabber, null);
    }

    // Expuesto para depuracion/configuracion externa segura.
    public void SetToggleGrab(bool enabled)
    {
        toggleGrab = enabled;
        ApplyMode();
        if (!toggleGrab) latched = GetGrabbedObject() != null;
    }

    public bool IsToggleGrabEnabled => toggleGrab;
}
