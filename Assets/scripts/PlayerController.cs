using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 6f;
    public float sprintMultiplier = 1.4f;
    public float acceleration = 20f;
    public float deceleration = 25f;
    public float rotationSpeed = 12f;

    [Header("Jump & Gravity")]
    public float gravity = -9.81f;
    public float jumpHeight = 1.2f;

    private CharacterController controller;
    private Transform cam;
    private Animator anim;

    private Vector3 planarVelocity;    // XZ movement
    private float verticalVelocity;    // Y movement

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        cam = Camera.main != null ? Camera.main.transform : null;
        anim = GetComponentInChildren<Animator>();
    }

    private void Update()
    {
        if (cam == null && Camera.main != null)
        {
            cam = Camera.main.transform;
        }

        HandleMovement();
        ApplyGravity();
        UpdateAnimation();
    }

    private void HandleMovement()
    {
        float h = Input.GetAxis("Horizontal");
        float v = Input.GetAxis("Vertical");

        // Camera-relative input
        Vector3 inputDir;
        if (cam != null)
        {
            Vector3 forward = cam.forward;
            Vector3 right = cam.right;
            forward.y = 0f;
            right.y = 0f;
            forward.Normalize();
            right.Normalize();
            inputDir = forward * v + right * h;
        }
        else
        {
            inputDir = new Vector3(h, 0f, v);
        }

        float inputMagnitude = Mathf.Clamp01(inputDir.magnitude);
        Vector3 moveDir = inputMagnitude > 0.001f ? inputDir.normalized : Vector3.zero;

        // Speed targets
        float speedMultiplier = (Input.GetKey(KeyCode.LeftShift) && inputMagnitude > 0.1f)
            ? sprintMultiplier
            : 1f;
        float targetSpeed = moveSpeed * speedMultiplier * inputMagnitude;
        float currentSpeed = planarVelocity.magnitude;
        float usedAccel = targetSpeed > currentSpeed ? acceleration : deceleration;

        Vector3 targetVelocity = moveDir * targetSpeed;
        planarVelocity = Vector3.MoveTowards(planarVelocity, targetVelocity, usedAccel * Time.deltaTime);

        // Rotate towards movement direction
        Vector3 horizontal = planarVelocity;
        if (horizontal.sqrMagnitude > 0.0001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(horizontal.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
        }

        // Jump
        if (controller.isGrounded && Input.GetButtonDown("Jump"))
        {
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
        }
    }

    private void ApplyGravity()
    {
        if (controller.isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f; // small downward force to keep grounded
        }

        verticalVelocity += gravity * Time.deltaTime;

        Vector3 motion = planarVelocity;
        motion.y = verticalVelocity;
        controller.Move(motion * Time.deltaTime);
    }

    private void UpdateAnimation()
    {
        if (anim == null) return;

        float planarSpeed = planarVelocity.magnitude;
        anim.SetFloat("MoveSpeed", planarSpeed);
    }
}
