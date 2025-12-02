using UnityEngine;

public class WeaponHitbox : MonoBehaviour
{
    public int damage = 20;

    private void OnTriggerEnter(Collider other)
    {
        Health h = other.GetComponentInParent<Health>();
        if (h != null)
        {
            h.TakeDamage(damage);
        }
    }
}
