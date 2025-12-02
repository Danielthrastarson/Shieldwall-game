using UnityEngine;

public enum Team
{
    Romans = 0,
    Britons = 1
}

public class TeamMember : MonoBehaviour
{
    public Team team = Team.Romans;
}
