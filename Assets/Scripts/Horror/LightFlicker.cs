using UnityEngine;

// Subtle intensity instability, not rapid full-screen flashes.
[RequireComponent(typeof(Light))]
public class LightFlicker : MonoBehaviour
{
    [Range(0f,.35f)] public float depth=.2f;
    [Range(.1f,2f)] public float frequency=.8f;
    Light lamp;
    float originalIntensity,phase;
    void OnEnable()
    {
        lamp=GetComponent<Light>();
        originalIntensity=lamp.intensity;
        phase=Random.Range(0f,100f);
    }
    void Update()
    {
        if (lamp==null || !lamp.enabled || GameplayUI.IsModal || Time.timeScale<=0f) return;
        float noise=Mathf.PerlinNoise(phase,Time.time*Mathf.Clamp(frequency,.1f,2f));
        lamp.intensity=originalIntensity*(1f-Mathf.Clamp(depth,0f,.35f)*noise);
    }
    void OnDisable() { if(lamp!=null) lamp.intensity=originalIntensity; }
}