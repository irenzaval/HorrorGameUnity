using UnityEngine;

// Optional, repeatable spatial sounds. Disabled until clips are assigned.
[RequireComponent(typeof(AudioSource))]
public class AmbientHorror : MonoBehaviour
{
    public AudioClip[] clips;
    [Min(1f)] public float minInterval=18f;
    [Min(1f)] public float maxInterval=45f;
    [Min(0f)] public float activationDistance=15f;
    [Range(0f,1f)] public float volume=.35f;
    AudioSource source;
    PlayerMovement player;
    float nextTime;
    void Start()
    {
        source=GetComponent<AudioSource>();
        player=FindFirstObjectByType<PlayerMovement>();
        Schedule();
    }
    void Schedule()
    {
        float min=Mathf.Max(1f,minInterval);
        nextTime=Time.time+Random.Range(min,Mathf.Max(min,maxInterval));
    }
    void Update()
    {
        if (GameplayUI.IsModal || Time.timeScale<=0f || Time.time<nextTime) return;
        Schedule();
        if (player==null || clips==null || clips.Length==0 || source.isPlaying ||
            Vector3.Distance(transform.position,player.transform.position)>activationDistance) return;
        var clip=clips[Random.Range(0,clips.Length)];
        if (clip!=null) source.PlayOneShot(clip,volume);
    }
    void OnDisable() { if (source!=null) source.Stop(); }
}