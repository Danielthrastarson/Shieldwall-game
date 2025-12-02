using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    private Health health;

    void Awake()
    {
        health = GetComponent<Health>();
        if (health == null)
        {
            health = gameObject.AddComponent<Health>();
        }
    }

    public void TakeDamage(int amount)
    {
        health.TakeDamage(amount);
    }
}
