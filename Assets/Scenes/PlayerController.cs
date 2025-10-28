using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 4f;
    public float rotationSharpness = 12f;
    public float gravity = -20f;

    [Header("References")]
    public Transform cameraTransform; // drag Main Camera (auto-fills if left empty)

    // ===== Stats =====
    [Header("Stats")]
    [Min(1)] public int maxHealth = 100;
    [Min(0)] public int currentHealth = 100;

    [Min(1)] public int maxStamina = 10;
    [Min(0)] public int currentStamina = 10;

    [Header("Stamina Regen")]
    [Min(0f)] public float staminaRegenPerSecond = 1f;
    [Tooltip("Enemy can disable this while you're inside its vision cone.")]
    public bool staminaRegenEnabled = true;

    // Internals
    private CharacterController controller;
    private InputAction moveAction;
    private float verticalVelocity;
    private float staminaRegenBuffer;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (!cameraTransform)
        {
            var cam = Camera.main;
            if (cam) cameraTransform = cam.transform;
        }
        currentHealth  = Mathf.Clamp(currentHealth, 0, maxHealth);
        currentStamina = Mathf.Clamp(currentStamina, 0, maxStamina);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void OnEnable()
    {
        moveAction = new InputAction("Move", InputActionType.Value);
        var wasd = moveAction.AddCompositeBinding("2DVector");
        wasd.With("Up",    "<Keyboard>/w");
        wasd.With("Down",  "<Keyboard>/s");
        wasd.With("Left",  "<Keyboard>/a");
        wasd.With("Right", "<Keyboard>/d");
        moveAction.AddBinding("<Gamepad>/leftStick");
        moveAction.Enable();
    }

    void OnDisable()
    {
        moveAction?.Disable();
    }

    void Update()
    {
        HandleMovement();
        HandleStaminaRegen();
    }

    // ===== Movement =====
    private void HandleMovement()
    {
        Vector2 move = moveAction.ReadValue<Vector2>();
        Vector3 input = new Vector3(move.x, 0f, move.y);

        Vector3 camF = cameraTransform ? cameraTransform.forward : Vector3.forward;
        Vector3 camR = cameraTransform ? cameraTransform.right   : Vector3.right;
        camF.y = 0f; camR.y = 0f; camF.Normalize(); camR.Normalize();

        Vector3 moveWorld = camF * input.z + camR * input.x;

        if (moveWorld.sqrMagnitude > 0.0001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(moveWorld, Vector3.up);
            float t = 1f - Mathf.Exp(-rotationSharpness * Time.deltaTime);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, t);
        }

        if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
        verticalVelocity += gravity * Time.deltaTime;

        Vector3 velocity = moveWorld.normalized * moveSpeed + Vector3.up * verticalVelocity;
        controller.Move(velocity * Time.deltaTime);
    }

    // ===== Stamina regen (pausable) =====
    private void HandleStaminaRegen()
    {
        if (!staminaRegenEnabled) return; // <— enemy toggles this
        if (currentStamina >= maxStamina || staminaRegenPerSecond <= 0f) return;

        staminaRegenBuffer += staminaRegenPerSecond * Time.deltaTime;
        if (staminaRegenBuffer >= 1f)
        {
            int pts = Mathf.FloorToInt(staminaRegenBuffer);
            staminaRegenBuffer -= pts;
            currentStamina = Mathf.Clamp(currentStamina + pts, 0, maxStamina);
        }
    }

    // ===== Public helpers =====
    public bool SpendStamina(int amount)
    {
        if (amount <= 0) return true;
        if (currentStamina < amount) return false;
        currentStamina -= amount;
        return true;
    }

    public void SetStaminaRegenEnabled(bool enabled) => staminaRegenEnabled = enabled;

    public void TakeDamage(int amount)
    {
        currentHealth = Mathf.Clamp(currentHealth - Mathf.Max(0, amount), 0, maxHealth);
        // add death logic if needed
    }

    public void Heal(int amount)
    {
        currentHealth = Mathf.Clamp(currentHealth + Mathf.Max(0, amount), 0, maxHealth);
    }

    public float Health01  => maxHealth <= 0 ? 0f : (float)currentHealth  / maxHealth;
    public float Stamina01 => maxStamina <= 0 ? 0f : (float)currentStamina / maxStamina;
}
