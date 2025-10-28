using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public class HitmanCamera : MonoBehaviour
{
    [Header("Target")]
    public Transform target;              // drag your Player here
    public float height = 1.6f;           // eye height
    public float shoulder = 0.55f;        // +right / –left shoulder offset
    public float distance = 3.2f;         // normal distance

    [Header("Look")]
    public float yawSensitivity = 180f;
    public float pitchSensitivity = 110f;
    public Vector2 pitchLimits = new Vector2(-25f, 60f);
    public float followSmooth = 0.08f;

    [Header("Aim (optional)")]
    public bool enableAimZoom = true;
    public float aimDistance = 2.4f;      // camera comes closer while aiming
    public float defaultFOV = 60f;
    public float aimFOV = 50f;

    [Header("Collision")]
    public float clipRadius = 0.2f;
    public LayerMask collisionMask = ~0;

    float yaw, pitch;
    Vector3 camVel;
    InputAction lookAction, aimAction, swapShoulderAction;
    Camera cam;

    void Awake()
    {
        cam = GetComponent<Camera>();
        if (cam) cam.fieldOfView = defaultFOV;
        if (target) yaw = target.eulerAngles.y; // start behind player
    }

    void OnEnable()
    {
        lookAction = new InputAction("Look", InputActionType.Value);
        lookAction.AddBinding("<Mouse>/delta");
        lookAction.AddBinding("<Gamepad>/rightStick");
        lookAction.Enable();

        aimAction = new InputAction("Aim", InputActionType.Button);
        aimAction.AddBinding("<Mouse>/rightButton");
        aimAction.AddBinding("<Gamepad>/leftTrigger");
        aimAction.Enable();

        swapShoulderAction = new InputAction("SwapShoulder", InputActionType.Button);
        swapShoulderAction.AddBinding("<Keyboard>/q");
        swapShoulderAction.AddBinding("<Keyboard>/v");
        swapShoulderAction.performed += _ => shoulder = -shoulder;
        swapShoulderAction.Enable();
    }

    void OnDisable()
    {
        lookAction?.Disable();
        aimAction?.Disable();
        if (swapShoulderAction != null)
        {
            swapShoulderAction.performed -= _ => shoulder = -shoulder;
            swapShoulderAction.Disable();
        }
    }

    void LateUpdate()
    {
        if (!target) return;

        // 1) Mouse/gamepad look
        Vector2 look = lookAction.ReadValue<Vector2>();
        yaw   += look.x * yawSensitivity   * Time.deltaTime;
        pitch -= look.y * pitchSensitivity * Time.deltaTime;
        pitch  = Mathf.Clamp(pitch, pitchLimits.x, pitchLimits.y);

        Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);

        // 2) Shoulder pivot near player
        Vector3 pivot = target.position + Vector3.up * height + target.right * shoulder;

        // 3) Desired distance (zoom when aiming)
        bool aiming = enableAimZoom && aimAction.IsPressed();
        float targetDistance = aiming ? aimDistance : distance;

        // 4) Basic clip / collision
        Vector3 desired = pivot - rot * Vector3.forward * targetDistance;
        Vector3 dir = (desired - pivot).normalized;
        float len = Vector3.Distance(pivot, desired);

        if (Physics.SphereCast(pivot, clipRadius, dir, out RaycastHit hit, len, collisionMask, QueryTriggerInteraction.Ignore))
            desired = pivot + dir * Mathf.Max(0.05f, hit.distance - 0.05f);

        // 5) Smooth follow & rotation
        transform.position = Vector3.SmoothDamp(transform.position, desired, ref camVel, followSmooth);
        transform.rotation = rot;

        if (cam) cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, aiming ? aimFOV : defaultFOV, 10f * Time.deltaTime);
    }
}
