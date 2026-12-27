using UnityEngine;

// The sound of the train, driven by the same numbers that move it.
//
// Engine: one loop per notch, so the engine note is the notch the driver has selected, with the
// ramp clip played over the change the way a diesel ramps between steps. Horn: on the button,
// held as long as the button is. Rail joints: counted off the distance the train has actually
// rolled, so the clatter comes at the rail's own rate and speeds up with the train instead of
// running on a timer that knows nothing about the speed. Wheels on rail: a rumble that follows
// the speed in both loudness and pitch.
public class TrainAudio : MonoBehaviour
{
    public TrainDrive drive;
    public float railLengthMetres = 25f;      // one clack pair per rail length
    public float engineVolume = 0.62f;
    public float rollingVolume = 0.34f;

    AudioSource engine;
    AudioSource transition;
    AudioSource horn;
    AudioSource joints;
    AudioSource rolling;
    AudioClip[] notchClips = new AudioClip[8];
    AudioClip upClip, downClip;
    int lastNotch = -1;
    float jointDistance;

    void Awake()
    {
        if (FindObjectOfType<AudioListener>() == null) gameObject.AddComponent<AudioListener>();

        engine = AddSource("Engine", true);
        transition = AddSource("Engine transition", false);
        horn = AddSource("Horn", false);
        joints = AddSource("Rail joints", false);
        rolling = AddSource("Wheels on rail", true);

        for (int i = 0; i < 8; i++)
            notchClips[i] = Resources.Load<AudioClip>("TrainAudio/engine_" + (i + 1));
        upClip = Resources.Load<AudioClip>("TrainAudio/engine_up");
        downClip = Resources.Load<AudioClip>("TrainAudio/engine_down");
        AudioClip hornClip = Resources.Load<AudioClip>("TrainAudio/horn");
        AudioClip jointClip = Resources.Load<AudioClip>("TrainAudio/joint");
        AudioClip rollClip = Resources.Load<AudioClip>("TrainAudio/rolling");

        if (hornClip != null) horn.clip = hornClip;
        if (jointClip != null) joints.clip = jointClip;
        if (rollClip != null)
        {
            rolling.clip = rollClip;
            rolling.volume = 0f;
            rolling.Play();
        }

        int loaded = 0;
        for (int i = 0; i < 8; i++) if (notchClips[i] != null) loaded++;
        Debug.Log("[SOUND] engine notches loaded: " + loaded + "/8, horn " + (hornClip != null) +
                  ", joint " + (jointClip != null) + ", rolling " + (rollClip != null));
        if (loaded == 0) Debug.LogError("[SOUND] no engine clips under Resources/TrainAudio");
    }

    AudioSource AddSource(string name, bool loop)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var source = go.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = loop;
        source.spatialBlend = 0f;
        return source;
    }

    void Start()
    {
        if (drive == null) drive = FindObjectOfType<TrainDrive>();
        SetNotch(0);
    }

    void Update()
    {
        if (drive == null) return;

        if (drive.notch != lastNotch)
            SetNotch(drive.notch);

        float speed = Mathf.Abs(drive.speed);
        float load = Mathf.Clamp01(speed / 18f);

        if (rolling != null && rolling.clip != null)
        {
            rolling.volume = rollingVolume * (0.18f + 0.82f * load);
            rolling.pitch = 0.85f + 0.45f * load;
        }

        if (engine != null)
            engine.pitch = 0.985f + 0.02f * Mathf.Clamp(drive.notch, 0, 8) / 8f + 0.01f * load;

        // Rail joints: counted off the distance rolled, so the rate is the real one.
        jointDistance += Mathf.Abs(drive.speed) * Time.deltaTime;
        if (jointDistance >= railLengthMetres)
        {
            jointDistance -= railLengthMetres;
            if (joints != null && joints.clip != null && speed > 0.7f)
                joints.PlayOneShot(joints.clip, Mathf.Clamp01(0.25f + 0.75f * load));
        }

        if (horn != null && horn.clip != null)
        {
            if (drive.hornPressed && !horn.isPlaying) horn.Play();
            else if (!drive.hornPressed && horn.isPlaying) horn.Stop();
        }
    }

    void SetNotch(int notch)
    {
        int previous = lastNotch;
        lastNotch = notch;
        int index = Mathf.Clamp(notch, 0, 7);

        // The engine ramps between steps rather than jumping: the transition clip plays over
        // the change, which is what a 7FDL sounds like going from notch 3 to notch 4.
        if (previous >= 0 && transition != null)
        {
            AudioClip ramp = notch > previous ? upClip : (notch < previous ? downClip : null);
            if (ramp != null) transition.PlayOneShot(ramp, 0.55f);
        }
        if (engine == null) return;
        AudioClip next = notchClips[index];
        if (next == null) return;
        if (engine.clip == next)
        {
            if (!engine.isPlaying) engine.Play();
            return;
        }
        engine.clip = next;
        engine.volume = engineVolume;
        engine.Play();
    }
}
