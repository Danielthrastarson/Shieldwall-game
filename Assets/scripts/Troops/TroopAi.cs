using UnityEngine;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(TroopUnit))]
public class TroopAI : MonoBehaviour
{
    private TroopUnit unit;
    private CharacterController controller;
    private Animator anim;

    private enum CombatState
    {
        Idle,
        MovingToSlot,
        ChasingTarget,
        Windup,
        Recover
    }

    private CombatState state = CombatState.Idle;

    private Health currentTargetHealth;
    private Transform currentTarget;
    private float stateTimer;

    private const float MAX_SLOT_OFFSET_MULTIPLIER = 1.5f;

    private bool isCharging;
    private float targetSearchRadius = 40f;
    private float attackRange = 2f;
    private float targetCheckInterval = 0.25f;
    private float nextTargetCheckTime;

    private const float NORMAL_SEARCH_MULT = 1.8f;
    private const float CHARGE_SEARCH_RANGE = 40f;

    private static readonly Collider[] targetBuffer = new Collider[64];

    // Animation state
    private float animMoveSpeed;
    private bool deathPlayed;

    public bool HasValidTarget =>
        isCharging &&
        currentTarget != null &&
        currentTargetHealth != null &&
        !currentTargetHealth.IsDead;

    private void Awake()
    {
        unit = GetComponent<TroopUnit>();
        controller = GetComponent<CharacterController>();
        anim = unit != null ? unit.animator : null;

        attackRange = unit != null ? unit.attackRange : attackRange;
    }

    private void Update()
    {
        // Death: stop AI and play death animation once
        if (unit.health == null || unit.health.IsDead)
        {
            if (!deathPlayed && anim != null)
            {
                anim.SetTrigger("Die");
                deathPlayed = true;
            }

            UpdateMoveAnimation(Vector3.zero);
            return;
        }

        if (isCharging)
        {
            ChargeUpdate();
        }
        else
        {
            NormalUpdate();
        }

        // Drive MoveSpeed from current controller velocity
        UpdateMoveAnimation(controller.velocity);
    }

    // ---------- EXTERNAL ORDERS ----------

    public void ForceCharge()
    {
        SetCharging(true);
    }

    public void SetCharging(bool value)
    {
        isCharging = value;
        nextTargetCheckTime = 0f;
        stateTimer = 0f;

        if (isCharging)
        {
            state = CombatState.ChasingTarget;
            currentTarget = null;
            currentTargetHealth = null;
        }
        else
        {
            currentTarget = null;
            currentTargetHealth = null;
            state = CombatState.MovingToSlot;
        }
    }

    // ---------- NORMAL (FORMATION) BEHAVIOR ----------

    private void NormalUpdate()
    {
        if (currentTargetHealth == null || currentTargetHealth.IsDead)
        {
            currentTargetHealth = FindClosestEnemyInRange(
                unit.attackRange * NORMAL_SEARCH_MULT,
                unit.attackRange * NORMAL_SEARCH_MULT
            );
            currentTarget = currentTargetHealth != null ? currentTargetHealth.transform : null;
        }

        switch (state)
        {
            case CombatState.Idle:
                TickIdle();
                break;
            case CombatState.MovingToSlot:
                TickMoveToSlot();
                break;
            case CombatState.ChasingTarget:
                TickChase();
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
        if (!IsInFormationSlot())
        {
            ChangeState(CombatState.MovingToSlot);
            return;
        }

        if (currentTargetHealth != null)
        {
            float dist = HorizontalDistance(currentTargetHealth.transform.position, transform.position);
            if (dist <= unit.attackRange * 1.5f)
            {
                ChangeState(CombatState.ChasingTarget);
                return;
            }
        }
    }

    private void TickMoveToSlot()
    {
        bool reached = MoveToFormationSlot();

        if (reached)
        {
            if (currentTargetHealth != null)
            {
                float dist = HorizontalDistance(currentTargetHealth.transform.position, transform.position);
                if (dist <= unit.attackRange * 1.5f)
                {
                    ChangeState(CombatState.ChasingTarget);
                    return;
                }
            }

            ChangeState(CombatState.Idle);
        }
    }

    private void TickChase()
    {
        if (currentTargetHealth == null || currentTargetHealth.IsDead)
        {
            currentTargetHealth = FindClosestEnemyInRange(
                unit.attackRange * NORMAL_SEARCH_MULT,
                unit.attackRange * NORMAL_SEARCH_MULT
            );
            currentTarget = currentTargetHealth != null ? currentTargetHealth.transform : null;

            if (currentTargetHealth == null)
            {
                currentTarget = null;
                ChangeState(CombatState.MovingToSlot);
                return;
            }
        }

        float distToTarget = HorizontalDistance(currentTargetHealth.transform.position, transform.position);

        if (!WithinAllowedOffsetFromSlot())
        {
            currentTarget = null;
            currentTargetHealth = null;
            ChangeState(CombatState.MovingToSlot);
            return;
        }

        if (distToTarget <= unit.attackRange)
        {
            Face(currentTargetHealth.transform.position);

            // Start attack windup and trigger animation
            if (anim != null)
            {
                anim.SetTrigger("Attack");
            }

            ChangeState(CombatState.Windup);
            stateTimer = unit.attackWindup;
            return;
        }

        if (distToTarget > unit.attackRange * 1.8f)
        {
            currentTarget = null;
            currentTargetHealth = null;
            ChangeState(CombatState.MovingToSlot);
            return;
        }

        MoveTowards(currentTargetHealth.transform.position);
    }

    // ---------- CHARGE BEHAVIOR ----------

    private void ChargeUpdate()
    {
        if (Time.time >= nextTargetCheckTime)
        {
            nextTargetCheckTime = Time.time + targetCheckInterval;
            currentTargetHealth = FindClosestEnemyInRange(targetSearchRadius, CHARGE_SEARCH_RANGE);
            currentTarget = currentTargetHealth != null ? currentTargetHealth.transform : null;
        }

        if (state == CombatState.Windup)
        {
            TickWindup();
            return;
        }

        if (state == CombatState.Recover)
        {
            TickRecover();
            return;
        }

        if (!HasValidTarget)
        {
            state = CombatState.ChasingTarget;
            currentTarget = null;
            currentTargetHealth = null;
            return;
        }

        float distToTarget = HorizontalDistance(currentTarget.position, transform.position);

        if (distToTarget <= attackRange)
        {
            Face(currentTarget.position);

            if (anim != null)
            {
                anim.SetTrigger("Attack");
            }

            ChangeState(CombatState.Windup);
            stateTimer = unit.attackWindup;
            return;
        }

        MoveTowards(currentTarget.position);
    }

    // ---------- STATE TICKS (SHARED) ----------

    private void TickWindup()
    {
        if (currentTargetHealth == null || currentTargetHealth.IsDead)
        {
            currentTargetHealth = isCharging
                ? FindClosestEnemyInRange(targetSearchRadius, CHARGE_SEARCH_RANGE)
                : FindClosestEnemyInRange(unit.attackRange * NORMAL_SEARCH_MULT, unit.attackRange * NORMAL_SEARCH_MULT);

            currentTarget = currentTargetHealth != null ? currentTargetHealth.transform : null;

            if (currentTargetHealth == null)
            {
                ChangeState(isCharging ? CombatState.ChasingTarget : CombatState.MovingToSlot);
                return;
            }
        }

        stateTimer -= Time.deltaTime;
        Face(currentTargetHealth.transform.position);

        if (stateTimer <= 0f)
        {
            float dist = HorizontalDistance(currentTargetHealth.transform.position, transform.position);
            bool canHit = dist <= attackRange * 1.2f;

            if (canHit)
            {
                currentTargetHealth.TakeDamage(unit.attackDamage);
            }

            ChangeState(CombatState.Recover);
            stateTimer = unit.attackCooldown;
        }
    }

    private void TickRecover()
    {
        stateTimer -= Time.deltaTime;

        if (stateTimer > 0f)
            return;

        if (isCharging)
        {
            ChangeState(CombatState.ChasingTarget);
            return;
        }

        if (currentTargetHealth != null &&
            !currentTargetHealth.IsDead &&
            HorizontalDistance(currentTargetHealth.transform.position, transform.position) <= unit.attackRange * 1.3f &&
            WithinAllowedOffsetFromSlot())
        {
            ChangeState(CombatState.ChasingTarget);
        }
        else
        {
            ChangeState(CombatState.MovingToSlot);
        }
    }

    // ---------- HELPERS ----------

    private void ChangeState(CombatState newState)
    {
        state = newState;
    }

    private bool MoveToFormationSlot()
    {
        if (unit.squad == null || unit.squad.followTarget == null || unit.squad.formation == null)
            return true;

        Vector3 slotPos = unit.squad.formation.GetSlotWorldPosition(
            unit.squad.followTarget,
            unit.formationIndex
        );

        slotPos.y = transform.position.y;

        Vector3 toSlot = slotPos - transform.position;
        float dist = toSlot.magnitude;

        float closeEnough = unit.squad.followRadius;
        float farEnough = unit.squad.followRadius + 0.15f;

        if (dist <= closeEnough)
        {
            return true;
        }

        if (dist > farEnough)
        {
            Vector3 dir = toSlot.normalized;
            controller.SimpleMove(dir * unit.moveSpeed);

            Quaternion lookRot = Quaternion.LookRotation(dir, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, lookRot, 10f * Time.deltaTime);
        }

        return dist <= closeEnough;
    }

    private bool IsInFormationSlot()
    {
        if (unit.squad == null || unit.squad.followTarget == null || unit.squad.formation == null)
            return true;

        Vector3 slotPos = unit.squad.formation.GetSlotWorldPosition(
            unit.squad.followTarget,
            unit.formationIndex
        );
        slotPos.y = transform.position.y;

        float dist = (slotPos - transform.position).magnitude;
        return dist <= unit.squad.followRadius;
    }

    private bool WithinAllowedOffsetFromSlot()
    {
        if (unit.squad == null || unit.squad.followTarget == null || unit.squad.formation == null)
            return true;

        Vector3 slotPos = unit.squad.formation.GetSlotWorldPosition(
            unit.squad.followTarget,
            unit.formationIndex
        );
        slotPos.y = transform.position.y;

        float distFromSlot = (slotPos - transform.position).magnitude;
        float maxOffset = unit.attackRange * MAX_SLOT_OFFSET_MULTIPLIER;

        return distFromSlot <= maxOffset;
    }

    private Health FindClosestEnemyInRange(float maxRange, float clampRange)
    {
        float bestDist = Mathf.Min(maxRange, clampRange);
        Health best = null;

        int hitCount = Physics.OverlapSphereNonAlloc(transform.position, bestDist, targetBuffer);
        for (int i = 0; i < hitCount; i++)
        {
            Collider col = targetBuffer[i];
            if (col == null) continue;

            TeamMember tm = col.GetComponentInParent<TeamMember>();
            if (tm == null) continue;
            if (unit.teamMember == null) continue;
            if (tm.team == unit.teamMember.team) continue;

            Health h = col.GetComponentInParent<Health>();
            if (h == null || h.IsDead) continue;

            float d = HorizontalDistance(h.transform.position, transform.position);
            if (d < bestDist)
            {
                bestDist = d;
                best = h;
            }
        }

        return best;
    }

    private void UpdateMoveAnimation(Vector3 velocity)
    {
        if (anim == null) return;

        Vector3 planar = new Vector3(velocity.x, 0f, velocity.z);
        float speed = planar.magnitude;

        animMoveSpeed = Mathf.Lerp(animMoveSpeed, speed, 10f * Time.deltaTime);
        anim.SetFloat("MoveSpeed", animMoveSpeed);
    }

    private void MoveTowards(Vector3 worldPos)
    {
        Vector3 dir = worldPos - transform.position;
        dir.y = 0f;

        if (dir.sqrMagnitude < 0.0001f)
            return;

        dir.Normalize();
        controller.SimpleMove(dir * unit.moveSpeed);

        Quaternion lookRot = Quaternion.LookRotation(dir, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, lookRot, 10f * Time.deltaTime);
    }

    private float HorizontalDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f;
        b.y = 0f;
        return Vector3.Distance(a, b);
    }

    private void Face(Vector3 worldPos)
    {
        Vector3 dir = worldPos - transform.position;
        dir.y = 0f;

        if (dir.sqrMagnitude < 0.001f) return;

        Quaternion lookRot = Quaternion.LookRotation(dir, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, lookRot, 12f * Time.deltaTime);
    }

    private void OnDrawGizmosSelected()
    {
        if (unit == null) unit = GetComponent<TroopUnit>();
        if (unit == null) return;

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, unit.attackRange);
    }
}
