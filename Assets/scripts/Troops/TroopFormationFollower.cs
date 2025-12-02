using UnityEngine;

[RequireComponent(typeof(TroopUnit))]
public class TroopFormationFollower : MonoBehaviour
{
    public float rotationSpeed = 10f;

    private TroopUnit unit;
    private CharacterController controller;
    private TroopAI troopAI;

    private void Awake()
    {
        unit = GetComponent<TroopUnit>();
        controller = GetComponent<CharacterController>();
        troopAI = GetComponent<TroopAI>();
    }

    private void Update()
    {
        // If TroopAI is driving this unit, let it handle movement/rotation.
        if (troopAI != null && troopAI.enabled)
            return;

        if (unit == null || unit.health == null || unit.health.IsDead)
            return;

        if (unit.squad == null || unit.squad.followTarget == null || unit.squad.formation == null)
            return;

        Vector3 slotPos = unit.squad.formation.GetSlotWorldPosition(
            unit.squad.followTarget,
            unit.formationIndex
        );
        slotPos.y = transform.position.y;

        Vector3 toSlot = slotPos - transform.position;
        float distance = toSlot.magnitude;

        if (distance <= unit.squad.followRadius)
            return;

        Vector3 dir = toSlot.normalized;
        Move(dir, unit.moveSpeed);

        if (dir.sqrMagnitude > 0.0001f)
        {
            Quaternion look = Quaternion.LookRotation(dir, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, look, rotationSpeed * Time.deltaTime);
        }
    }

    private void Move(Vector3 dir, float speed)
    {
        if (controller != null && controller.enabled)
        {
            controller.SimpleMove(dir * speed);
        }
        else
        {
            transform.position += dir * speed * Time.deltaTime;
        }
    }
}
