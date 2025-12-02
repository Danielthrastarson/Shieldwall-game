using UnityEngine;

public class HitFeedback : MonoBehaviour
{
    [Header("Optional")]
    public ParticleSystem hitParticles;
    public AudioSource hitAudio;

    public void Play()
    {
        if (hitParticles != null)
            hitParticles.Play();

        if (hitAudio != null)
            hitAudio.Play();
    }
}
