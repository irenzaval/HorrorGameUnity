using System.Collections;
using UnityEngine;
using UnityEngine.Events;

// A reusable, optional scare. No mandatory puzzle state is changed by default.
[RequireComponent(typeof(AudioSource))]
public class HorrorEvent : MonoBehaviour
{
    [Header("Timing")]
    public bool oneShot = true;
    [Range(0f,1f)] public float probability = 1f;
    [Min(0f)] public float delay = 0.3f;
    [Min(0f)] public float cooldown = 15f;
    [Header("Sound")]
    public AudioClip scareSound;
    [Range(0f,1f)] public float volume = .7f;
    [Header("Temporary blackout")]
    public Light[] lights;
    [Min(0f)] public float blackoutDuration = 2f;
    [Header("Apparition")]
    public GameObject apparition;
    [Min(.1f)] public float apparitionDuration = .8f;
    [Header("Optional door (never locks)")]
    public DoorController doorToClose;
    public UnityEvent onTriggered = new UnityEvent();

    public bool IsRunning { get; private set; }
    bool fired, captured, apparitionWasActive;
    float nextAllowed;
    Coroutine routine;
    bool[] lightStates;
    Light[] capturedLights;
    GameObject capturedApparition;

    public void Trigger()
    {
        if (!isActiveAndEnabled || IsRunning || (oneShot && fired) ||
            Time.time < nextAllowed || GameplayUI.IsModal || Time.timeScale <= 0f) return;
        nextAllowed = Time.time + Mathf.Max(0f,cooldown);
        if (Random.value >= probability && probability < 1f) return;
        fired = true;
        IsRunning = true;
        routine = StartCoroutine(PlayEvent());
    }

    IEnumerator PlayEvent()
    {
        // Always yield once, so the coroutine handle is assigned before cleanup.
        yield return null;
        if (delay > 0f) yield return new WaitForSeconds(delay);
        while (GameplayUI.IsModal || Time.timeScale <= 0f) yield return null;
        var source = GetComponent<AudioSource>();
        if (scareSound != null) source.PlayOneShot(scareSound, volume);

        capturedLights = lights == null ? new Light[0] : (Light[])lights.Clone();
        lightStates = new bool[capturedLights.Length];
        // Snapshot all lights before changing any (including repeated references).
        for (int i=0;i<capturedLights.Length;i++)
            if (capturedLights[i] != null) lightStates[i] = capturedLights[i].enabled;
        capturedApparition = apparition;
        apparitionWasActive = capturedApparition != null && capturedApparition.activeSelf;
        captured = true;
        if (blackoutDuration > 0f)
            foreach (var light in capturedLights) if (light != null) light.enabled = false;
        if (capturedApparition != null) capturedApparition.SetActive(true);
        if (doorToClose != null) doorToClose.TryScareClose();
        onTriggered.Invoke();

        float elapsed=0f;
        bool lightsRestored = blackoutDuration <= 0f;
        bool apparitionRestored = capturedApparition == null;
        while (!lightsRestored || !apparitionRestored)
        {
            yield return null;
            elapsed += Time.deltaTime;
            if (!lightsRestored && elapsed >= blackoutDuration)
            { RestoreLights(); lightsRestored=true; }
            if (!apparitionRestored && elapsed >= apparitionDuration)
            { RestoreApparition(); apparitionRestored=true; }
        }
        captured=false;
        IsRunning=false;
        routine=null;
        nextAllowed=Time.time+Mathf.Max(0f,cooldown);
    }

    void RestoreLights()
    {
        if (capturedLights == null || lightStates == null) return;
        for (int i=0;i<capturedLights.Length;i++)
            if (capturedLights[i]!=null) capturedLights[i].enabled=lightStates[i];
        capturedLights=null; lightStates=null;
    }
    void RestoreApparition()
    {
        if (capturedApparition!=null) capturedApparition.SetActive(apparitionWasActive);
        capturedApparition=null;
    }
    void OnDisable()
    {
        if (routine!=null) StopCoroutine(routine);
        if (captured) { RestoreLights(); RestoreApparition(); }
        captured=false; IsRunning=false; routine=null;
        var source=GetComponent<AudioSource>();
        if (source!=null) source.Stop();
    }
}