using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public class EnemyAI : MonoBehaviour, IDamageable
{
    // ========= Singleton (only one enemy active) =========
    private static EnemyAI activeInstance;

    // ========= Health =========
    [Header("HP")]
    [Min(1)] public int maxHealth = 50;
    [Min(0)] public int currentHealth = 50;

    // ========= Vision cone =========
    [Header("Vision Cone")]
    [Min(0f)] public float visionDistance = 8f;          // reach
    [Range(1f, 180f)] public float visionAngle = 90f;    // full cone angle
    [Min(0f)] public float eyeHeight = 1.5f;
    public bool requireLineOfSight = true;
    public LayerMask obstructionMask = ~0;               // walls/obstacles, exclude Player

    // ========= Target & chase =========
    [Header("Chase")]
    public Transform player;                              // assign or auto-find by tag
    public string playerTag = "Player";
    [Min(0f)] public float moveSpeed = 2.5f;
    [Min(0f)] public float rotationSharpness = 10f;

    // ========= Stamina drain =========
    [Header("Stamina Drain")]
    [Tooltip("Drains this many stamina points per second while player is inside the cone.")]
    [Min(0f)] public float staminaDrainPerSecond = 1f;

    // ========= Visual toggles on death (optional) =========
    [Header("Death Visuals (optional)")]
    public Collider[] collidersToToggle;
    public Renderer[] renderersToToggle;

    // ========= Debug =========
    [Header("Debug")]
    public bool drawConeRuntime = true;
    public Color coneColor = new Color(1f, 0.4f, 0f, 1f);

    // ========= Internals =========
    private enum State { Normal, Chase, Dead }
    private State state = State.Normal;

    private Vector3 spawnPos;
    private Quaternion spawnRot;
    private InputAction respawnAction;
    private float drainBuffer;
    private PlayerController playerController;

    // ====== Lifecycle ======
    void Awake()
    {
        if (activeInstance != null && activeInstance != this)
        {
            Debug.LogWarning("[EnemyAI] Another enemy is already active. Disabling this one.");
            gameObject.SetActive(false);
            return;
        }
        activeInstance = this;

        spawnPos = transform.position;
        spawnRot = transform.rotation;

        if (collidersToToggle == null || collidersToToggle.Length == 0)
            collidersToToggle = GetComponentsInChildren<Collider>(true);
        if (renderersToToggle == null || renderersToToggle.Length == 0)
            renderersToToggle = GetComponentsInChildren<Renderer>(true);

        currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);
    }

    void OnEnable()
    {
        respawnAction = new InputAction("Respawn", InputActionType.Button);
        respawnAction.AddBinding("<Keyboard>/f3");
        respawnAction.AddBinding("<Keyboard>/r");  // mac-friendly
        respawnAction.performed += OnRespawnPressed;
        respawnAction.Enable();
    }

    void OnDisable()
    {
        if (playerController) playerController.SetStaminaRegenEnabled(true); // safety
        if (activeInstance == this) activeInstance = null;

        if (respawnAction != null)
        {
            respawnAction.performed -= OnRespawnPressed;
            respawnAction.Disable();
            respawnAction.Dispose();
            respawnAction = null;
        }
    }

    void Start()
    {
        if (!player)
        {
            var go = GameObject.FindGameObjectWithTag(playerTag);
            if (go) player = go.transform;
        }
        if (player) playerController = player.GetComponent<PlayerController>();
        LogState("Normal");
    }

    void Update()
    {
        // manual respawn fallback
        var kb = Keyboard.current;
        if (kb != null && (kb.rKey.wasPressedThisFrame || kb.f3Key.wasPressedThisFrame))
            RespawnAtSpawn();

        if (!player) return;
        if (state == State.Dead) return;

        bool seesPlayer = IsPlayerInVisionCone(out _);

        if (seesPlayer)
        {
            if (playerController) playerController.SetStaminaRegenEnabled(false); // ← pause regen
            SetState(State.Chase);
            ChaseTowards(player.position);
            DrainPlayerStaminaPerSecond(staminaDrainPerSecond);
        }
        else
        {
            if (playerController) playerController.SetStaminaRegenEnabled(true);  // ← resume regen
            SetState(State.Normal);
        }

        if (drawConeRuntime) DebugDrawVisionConeRuntime();
    }

    // ====== Vision ======
    bool IsPlayerInVisionCone(out float distanceOut)
    {
        Vector3 eye = transform.position + Vector3.up * eyeHeight;
        Vector3 toPlayer = (player.position + Vector3.up * eyeHeight) - eye;

        float dist = toPlayer.magnitude;
        distanceOut = dist;
        if (dist > visionDistance || dist <= Mathf.Epsilon) return false;

        Vector3 fwd = transform.forward; fwd.y = 0f; fwd.Normalize();
        Vector3 flatToPlayer = toPlayer; flatToPlayer.y = 0f; flatToPlayer.Normalize();
        if (fwd.sqrMagnitude < 1e-6f || flatToPlayer.sqrMagnitude < 1e-6f) return false;

        float ang = Vector3.Angle(fwd, flatToPlayer);
        if (ang > visionAngle * 0.5f) return false;

        if (requireLineOfSight)
        {
            if (Physics.Raycast(eye, toPlayer.normalized, out RaycastHit hit, dist, obstructionMask, QueryTriggerInteraction.Ignore))
            {
                if (hit.transform != player && hit.transform.root != player) return false;
            }
        }
        
        return true;
    }

    // ====== Movement ======
    void ChaseTowards(Vector3 targetPos)
    {
        Vector3 to = targetPos - transform.position; to.y = 0f;
        if (to.sqrMagnitude < 0.01f) return;

        float dt = Time.deltaTime;
        Quaternion targetRot = Quaternion.LookRotation(to.normalized, Vector3.up);
        float t = 1f - Mathf.Exp(-rotationSharpness * dt);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, t);
        transform.position += transform.forward * moveSpeed * dt;
    }

    // ====== Damage / Death / Respawn ======
    public void TakeDamage(int damage)
    {
        if (state == State.Dead) return;

        currentHealth = Mathf.Clamp(currentHealth - Mathf.Max(0, damage), 0, maxHealth);
        Debug.Log($"Enemy STATE: Damaged (took {damage}). HP={currentHealth}/{maxHealth}");
        if (currentHealth <= 0) Die();
    }

    void Die()
    {
        if (playerController) playerController.SetStaminaRegenEnabled(true); // safety
        SetState(State.Dead);
        ToggleBody(false);
    }

    void OnRespawnPressed(InputAction.CallbackContext _) => RespawnAtSpawn();

    [ContextMenu("Respawn Now")]
    public void RespawnAtSpawn()
    {
        transform.position = spawnPos;
        transform.rotation = spawnRot;
        currentHealth = maxHealth;
        ToggleBody(true);
        SetState(State.Normal);
    }

    void ToggleBody(bool enabled)
    {
        foreach (var r in renderersToToggle) if (r) r.enabled = enabled;
        foreach (var c in collidersToToggle) if (c) c.enabled = enabled;
    }

    // ====== Stamina drain (net -1/sec while inside cone) ======
    void DrainPlayerStaminaPerSecond(float perSec)
    {
        if (perSec <= 0f || playerController == null) return;

        drainBuffer += perSec * Time.deltaTime;
        if (drainBuffer >= 1f)
        {
            int pts = Mathf.FloorToInt(drainBuffer);
            drainBuffer -= pts;
            for (int i = 0; i < pts; i++)
            {
                bool spent = playerController.SpendStamina(1);
                if (!spent) break; // stops at 0
            }
        }
    }

    // ====== State logs ======
    void SetState(State newState)
    {
        if (state == newState) return;
        state = newState;
        LogState(state.ToString());
    }

    void LogState(string label) => Debug.Log($"Enemy STATE: {label}");

    // ====== Debug drawing ======
    void DebugDrawVisionConeRuntime(int segments = 20)
    {
        Vector3 eye = transform.position + Vector3.up * eyeHeight;
        Vector3 fwd = transform.forward; fwd.y = 0f; fwd.Normalize();
        if (fwd.sqrMagnitude < 1e-6f) fwd = transform.forward;

        float half = visionAngle * 0.5f;
        Quaternion leftRot  = Quaternion.AngleAxis(-half, Vector3.up);
        Quaternion rightRot = Quaternion.AngleAxis( half, Vector3.up);
        Vector3 left  = leftRot  * fwd;
        Vector3 right = rightRot * fwd;

        Debug.DrawLine(eye, eye + left  * visionDistance, coneColor);
        Debug.DrawLine(eye, eye + right * visionDistance, coneColor);

        Vector3 prev = eye + left * visionDistance;
        float step = visionAngle / segments;
        for (int i = 1; i <= segments; i++)
        {
            Quaternion rot = Quaternion.AngleAxis(-half + step * i, Vector3.up);
            Vector3 next = eye + (rot * fwd) * visionDistance;
            Debug.DrawLine(prev, next, coneColor);
            prev = next;
        }
    }
}
