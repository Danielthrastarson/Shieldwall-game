using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(FormationController))]
public class SquadController : MonoBehaviour
{
    public Team team = Team.Romans;
    public Transform followTarget;
    public float followRadius = 0.3f;   // how close each soldier tries to be to its slot
    public bool useFormation = true;

    public List<TroopUnit> members = new List<TroopUnit>();

    [HideInInspector]
    public FormationController formation;

    public bool isCharging;
    public float chargeEndGraceTime = 2.5f;
    public float lastEnemySeenTime;

    private void Awake()
    {
        formation = GetComponent<FormationController>();

        for (int i = 0; i < members.Count; i++)
        {
            TroopUnit m = members[i];
            if (m == null) continue;

            m.squad = this;
            m.formationIndex = i;

            TeamMember tm = m.teamMember != null ? m.teamMember : m.GetComponent<TeamMember>();
            if (tm != null)
            {
                tm.team = team;
                m.teamMember = tm;
            }
        }
    }

    private void Update()
    {
        // Only manage charge timeout here. Formation logic lives in TroopAI.
        if (!isCharging) return;

        bool anyTarget = false;

        for (int i = 0; i < members.Count; i++)
        {
            TroopUnit m = members[i];
            if (m == null) continue;

            TroopAI ai = m.GetComponent<TroopAI>();
            if (ai == null) continue;

            if (ai.HasValidTarget)
            {
                anyTarget = true;
                break;
            }
        }

        if (anyTarget)
        {
            lastEnemySeenTime = Time.time;
        }
        else if (Time.time - lastEnemySeenTime > chargeEndGraceTime)
        {
            EndCharge();
        }
    }

    /// <summary>
    /// Order all squad members to charge: they will ignore formation
    /// and aggressively chase enemies until combat is over.
    /// </summary>
    public void IssueCharge()
    {
        Debug.Log("SquadController: IssueCharge called.");
        StartCharge();
    }

    public void StartCharge()
    {
        if (isCharging)
        {
            Debug.Log("SquadController: Already charging, restarting timer.");
        }
        else
        {
            Debug.Log("SquadController: StartCharge.");
        }

        isCharging = true;
        lastEnemySeenTime = Time.time;

        for (int i = 0; i < members.Count; i++)
        {
            TroopUnit m = members[i];
            if (m == null) continue;

            TroopAI ai = m.GetComponent<TroopAI>();
            if (ai != null)
            {
                ai.SetCharging(true);
            }
        }
    }

    /// <summary>
    /// Public so commander orders (1 / 2 / move) can cancel an ongoing charge.
    /// </summary>
    public void EndCharge()
    {
        if (!isCharging)
            return;

        Debug.Log("SquadController: EndCharge.");

        isCharging = false;
        useFormation = true;

        for (int i = 0; i < members.Count; i++)
        {
            TroopUnit m = members[i];
            if (m == null) continue;

            TroopAI ai = m.GetComponent<TroopAI>();
            if (ai != null)
            {
                ai.SetCharging(false);
            }
        }
    }
}
