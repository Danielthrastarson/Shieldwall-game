using UnityEngine;

[RequireComponent(typeof(Health))]
[RequireComponent(typeof(TeamMember))]
public class TroopUnit : MonoBehaviour
{
    [Header("Links")]
    public SquadController squad;
    public Health health;
    public TeamMember teamMember;

    [Header("Movement")]
    public float moveSpeed = 3f;

    [Header("Combat")]
    public float attackRange = 1.6f;      // distance to start attacking
    public float attackWindup = 0.3f;     // time before damage lands
    public float attackCooldown = 0.8f;   // time after hit before next attack
    public int attackDamage = 15;

    [HideInInspector]
    public int formationIndex = 0;  // slot in the formation

    private void Awake()
    {
        if (health == null)
            health = GetComponent<Health>();
        if (teamMember == null)
            teamMember = GetComponent<TeamMember>();
    }
}
