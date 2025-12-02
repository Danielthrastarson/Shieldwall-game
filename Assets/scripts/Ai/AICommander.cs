using UnityEngine;

public class AICommander : MonoBehaviour
{
    public Transform target;      // usually the Player
    public float moveSpeed = 3f;

    private void Update()
    {
        if (target == null) return;

        Vector3 toTarget = target.position - transform.position;
        toTarget.y = 0f;

        if (toTarget.sqrMagnitude < 0.01f) return;

        Vector3 dir = toTarget.normalized;
        transform.position += dir * moveSpeed * Time.deltaTime;
    }
}
