using UnityEngine;

public class PlayerCombat : MonoBehaviour
{
    [Header("Attack Settings")]
    public float attackRange = 2.5f;
    public float attackRadius = 1.3f;
    public float attackAngle = 90f;
    public int attackDamage = 35;

    public float windupTime = 0.25f;
    public float recoveryTime = 0.45f;

    [Header("Feedback")]
    public bool useCameraShake = true;
    public float shakeDuration = 0.1f;
    public float shakeIntensity = 0.2f;

    [Header("Debug")]
    public bool drawDebugGizmos = true;

    private enum CombatState
    {
        Idle,
        Windup,
        Recover
    }

    private CombatState state = CombatState.Idle;
    private float stateTimer = 0f;
    private Vector3 attackDirection;

    private Animator anim;
    private Quaternion originalRotation;

    // Cached refs
    private Camera mainCam;
    private CameraShake camShake;

    private void Awake()
    {
        anim = GetComponentInChildren<Animator>();

        mainCam = Camera.main;
        if (mainCam != null)
        {
            camShake = mainCam.GetComponent<CameraShake>();
        }
    }

    private void Update()
    {
        switch (state)
        {
            case CombatState.Idle:
                TickIdle();
                break;

            case CombatState.Windup:
                TickWindup();
                break;

            case CombatState.Recover:
                TickRecover();
                break;
        }
    }

    private void TickIdle()
    {
        if (Input.GetMouseButtonDown(0))
        {
            StartAttack();
        }
    }

    private void TickWindup()
    {
        stateTimer -= Time.deltaTime;

        if (stateTimer <= 0f)
        {
            PerformHit();
            state = CombatState.Recover;
            stateTimer = recoveryTime;
        }
    }

    private void TickRecover()
    {
        // If player starts moving, cancel recovery early for responsiveness
        float h = Input.GetAxis("Horizontal");
        float v = Input.GetAxis("Vertical");
        if (Mathf.Abs(h) > 0.1f || Mathf.Abs(v) > 0.1f)
        {
            transform.rotation = originalRotation;
            state = CombatState.Idle;
            return;
        }

        // Smoothly rotate back to the original facing
        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            originalRotation,
            10f * Time.deltaTime
        );

        stateTimer -= Time.deltaTime;

        if (stateTimer <= 0f)
        {
            // Snap to final rotation
            transform.rotation = originalRotation;
            state = CombatState.Idle;
        }
    }

    private void StartAttack()
    {
        if (mainCam == null)
        {
            mainCam = Camera.main;
            if (mainCam != null && camShake == null)
                camShake = mainCam.GetComponent<CameraShake>();
        }

        if (mainCam == null)
        {
            Debug.LogWarning("PlayerCombat: No main camera found.");
            return;
        }

        // Save rotation BEFORE any spin happens
        originalRotation = transform.rotation;

        Vector3 forward = mainCam.transform.forward;
        forward.y = 0f;

        if (forward.sqrMagnitude < 0.001f)
            forward = transform.forward;

        attackDirection = forward.normalized;

        // Turn toward attack direction
        Quaternion lookRot = Quaternion.LookRotation(attackDirection, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, lookRot, 1f);

        // Trigger attack animation
        if (anim != null)
        {
            anim.ResetTrigger("Attack");
            anim.SetTrigger("Attack");
        }

        state = CombatState.Windup;
        stateTimer = windupTime;
    }

    private void PerformHit()
    {
        Vector3 origin = transform.position + Vector3.up * 1.2f;
        Vector3 center = origin + attackDirection * (attackRange * 0.5f);

        Collider[] hits = Physics.OverlapSphere(center, attackRadius);
        float maxAngle = attackAngle * 0.5f;

        bool hitSomeone = false;

        foreach (Collider col in hits)
        {
            if (col.attachedRigidbody != null &&
                col.attachedRigidbody.gameObject == this.gameObject)
                continue;

            Health h = col.GetComponentInParent<Health>();
            if (h == null || h.IsDead) continue;
            if (h.gameObject == this.gameObject) continue;

            TeamMember tm = h.GetComponent<TeamMember>() ??
                            h.GetComponentInParent<TeamMember>();
            TeamMember myTeam = GetComponent<TeamMember>();

            if (tm != null && myTeam != null && tm.team == myTeam.team)
                continue;

            Vector3 toTarget = h.transform.position - origin;
            toTarget.y = 0f;

            float angle = Vector3.Angle(attackDirection, toTarget);
            if (angle > maxAngle) continue;

            float dist = toTarget.magnitude;
            if (dist > attackRange) continue;

            h.TakeDamage(attackDamage);
            hitSomeone = true;

            // Hit feedback on the victim
            HitFeedback feedback = h.GetComponent<HitFeedback>() ??
                                   h.GetComponentInChildren<HitFeedback>();
            if (feedback != null)
            {
                feedback.Play();
            }
        }

        // Camera shake once if we actually hit anyone
        if (hitSomeone && useCameraShake && camShake != null)
        {
            camShake.Shake(shakeDuration, shakeIntensity);
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (!drawDebugGizmos) return;

        Gizmos.color = Color.cyan;

        Vector3 origin = transform.position + Vector3.up * 1.2f;
        Vector3 forward = Application.isPlaying ? attackDirection : transform.forward;
        Vector3 center = origin + forward * (attackRange * 0.5f);

        Gizmos.DrawWireSphere(center, attackRadius);
    }
}
