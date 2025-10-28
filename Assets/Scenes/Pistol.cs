using UnityEngine;
using UnityEngine.InputSystem;

[AddComponentMenu("Combat/Pistol (Raycast)")]
[DisallowMultipleComponent]
public class Pistol : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Camera used to aim. Leave empty and it auto-finds Camera.main or a child Camera.")]
    public Transform cameraTransform;

    [Tooltip("Point where the shot originates / muzzle VFX appear (auto-created if missing).")]
    public Transform muzzlePoint;

    [Header("Pistol Stats (editable)")]
    [Min(0.01f)] public float cadence = 3f; // shots per second
    [Min(0f)]    public float range   = 50f;
    [Min(1)]     public int   damage  = 25;

    [Header("Effects (optional)")]
    public GameObject impactPrefab;   // spawn at hit point
    public ParticleSystem muzzleFlash; // small flash at muzzle

    [Header("Hit Detection")]
    public LayerMask hittableLayers = ~0; // by default hits everything

    [Header("Debug")]
    public bool drawDebugRay = true;

    float lastShotTime = -999f;
    InputAction fireAction;

    // ---------- Lifecycle ----------
    void Reset() { AutoWireCamera(); AutoFindOrCreateMuzzlePoint(); }
    void Awake() { if (!cameraTransform) AutoWireCamera(); if (!muzzlePoint) AutoFindOrCreateMuzzlePoint(); }
    void OnValidate() { if (!cameraTransform) AutoWireCamera(); if (!muzzlePoint) AutoFindOrCreateMuzzlePoint(); }

    void OnEnable()
    {
        fireAction = new InputAction("Fire", InputActionType.Button);
        fireAction.AddBinding("<Mouse>/leftButton");
        fireAction.AddBinding("<Gamepad>/rightTrigger");
        fireAction.performed += OnFirePerformed; // fires once per click/press
        fireAction.Enable();
    }

    void OnDisable()
    {
        if (fireAction != null)
        {
            fireAction.performed -= OnFirePerformed;
            fireAction.Disable();
            fireAction.Dispose();
            fireAction = null;
        }
    }

    void Update()
    {
        if (drawDebugRay && cameraTransform)
        {
            Vector3 origin = muzzlePoint ? muzzlePoint.position : cameraTransform.position;
            Debug.DrawRay(origin, cameraTransform.forward * Mathf.Min(range, 100f), Color.yellow);
        }
    }

    // ---------- Firing ----------
    void OnFirePerformed(InputAction.CallbackContext ctx) => TryFire();

    void TryFire()
    {
        float cooldown = 1f / Mathf.Max(0.01f, cadence);
        if (Time.time - lastShotTime < cooldown) return; // respect cadence
        lastShotTime = Time.time;
        Fire();
    }

    void Fire()
    {
        if (muzzleFlash) muzzleFlash.Play();

        Vector3 origin = muzzlePoint ? muzzlePoint.position
                                     : (cameraTransform ? cameraTransform.position : transform.position);
        Vector3 dir    = cameraTransform ? cameraTransform.forward : transform.forward;

        if (Physics.Raycast(origin, dir, out RaycastHit hit, range, hittableLayers, QueryTriggerInteraction.Ignore))
        {
            if (impactPrefab) Instantiate(impactPrefab, hit.point, Quaternion.LookRotation(hit.normal));

            // Apply damage
            var damageable = hit.collider.GetComponentInParent<IDamageable>();
            if (damageable != null) damageable.TakeDamage(damage);
            else
            {
                // Fallback to EnemyHealth if not using the interface elsewhere
                var enemy = hit.collider.GetComponentInParent<EnemyHealth>();
                if (enemy != null) enemy.TakeDamage(damage);
            }

            // Optional push
            if (hit.rigidbody && !hit.rigidbody.isKinematic)
                hit.rigidbody.AddForceAtPosition(dir * 50f, hit.point, ForceMode.Impulse);
        }
    }

    // ---------- Helpers ----------
    void AutoWireCamera()
    {
        var cam = GetComponentInChildren<Camera>() ?? Camera.main;
        cameraTransform = cam ? cam.transform : transform;
    }

    void AutoFindOrCreateMuzzlePoint()
    {
        var found = transform.Find("MuzzlePoint");
        if (found) { muzzlePoint = found; return; }

        var go = new GameObject("MuzzlePoint");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, -0.05f, 0.2f);
        go.transform.localRotation = Quaternion.identity;
        muzzlePoint = go.transform;
    }
}
