using UnityEngine;

public class CameraShake : MonoBehaviour
{
    private Vector3 originalPos;
    private float shakeTime;
    private float shakeIntensity;

    private void Awake()
    {
        originalPos = transform.localPosition;
    }

    private void LateUpdate()
    {
        if (shakeTime > 0f)
        {
            shakeTime -= Time.deltaTime;
            Vector3 offset = Random.insideUnitSphere * shakeIntensity;
            transform.localPosition = originalPos + offset;
        }
        else
        {
            transform.localPosition = originalPos;
        }
    }

    public void Shake(float duration, float intensity)
    {
        shakeTime = duration;
        shakeIntensity = intensity;
    }
}
