using UnityEngine;

// The sound of the train, driven by the same numbers that move it.
//
// Two sets of clips, the recorded one first and the synthesised one behind it:
//   Resources/TrainAudioRecorded  the GE 7FDL16 notched engine (idle 1-8 and the ramps between
//                                 them), the Nathan P-3R4 horn as a start plus a loop, and the
//                                 coach's own recording for the wheels on the rail. These are
//                                 the user's supplied assets; he states he holds the rights to
//                                 them. Their licences are listed in CREDITS.md.
//   Resources/TrainAudio          the synthesised set built here from nothing, which carries no
//                                 licence at all. It plays if the recorded pack is ever removed.
//
// Engine: the notch the driver has selected is the loop that plays, with the ramp for that
// exact step played over the change, which is how the engine sound was built to work. Horn: the
// two-part Nathan horn, start then loop, for as long as the button is held. Rail joints: counted
// off the distance the train has actually rolled, so the clatter comes at the rail's own rate and
// speeds up with the train. Wheels on rail: a bed that follows the speed in loudness and pitch.
public class TrainAudio : MonoBehaviour
{
    public TrainDrive drive;
    public float railLengthMetres = 25f;
    // He hears the engine and not the coach, and he has said so: the wheels and the joints over
    // the rails should carry the rhythm with the engine under them, not over them. The engine is
    // down to a bed you can still hear the note of, and the coach is at full.
    public float engineVolume = 0.26f;
    public float rollingVolume = 1.0f;

    AudioSource engine;
    AudioSource transition;
    AudioSource hornStart;
    AudioSource hornLoop;
    AudioSource joints;
    AudioSource rolling;

    AudioClip[] notchClips = new AudioClip[8];
    AudioClip[] upRamp = new AudioClip[7];     // notch n -> n+1 in slot n-1
    AudioClip[] downRamp = new AudioClip[7];   // notch n+1 -> n in slot n-1
    bool recorded;

    int lastNotch = -1;
    float jointDistance;

    void Awake()
    {
        if (FindObjectOfType<AudioListener>() == null) gameObject.AddComponent<AudioListener>();

        engine = AddSource("Engine", true);
        transition = AddSource("Engine transition", false);
        hornStart = AddSource("Horn start", false);
        hornLoop = AddSource("Horn loop", true);
        joints = AddSource("Rail joints", false);
        rolling = AddSource("Wheels on rail", true);

        recorded = LoadSet("TrainAudioRecorded");
        if (!recorded)
        {
            Debug.LogWarning("[SOUND] recorded pack not found, using the synthesised set");
            LoadSet("TrainAudio");
        }

        AudioClip joint = Resources.Load<AudioClip>("TrainAudio/joint");
        if (joint != null) joints.clip = joint;
        if (joints.clip == null && rolling.clip != null) joints.clip = rolling.clip;
        Debug.Log("[SOUND] coach bed " + (rolling.clip != null ? rolling.clip.name : "MISSING")
                  + " at volume " + rollingVolume.ToString("F2") + ", rail joints "
                  + (joints.clip != null ? joints.clip.name : "MISSING") + ", engine " + engineVolume.ToString("F2"));

        Debug.Log("[SOUND] " + (recorded ? "recorded" : "synthesised") + " set: " + Loaded() + "/8 notches, ramps "
                  + Ramps() + "/14, horn " + (hornStart.clip != null && hornLoop.clip != null)
                  + ", rolling " + (rolling.clip != null) + ", joints " + (joints.clip != null));
        if (Loaded() == 0) Debug.LogError("[SOUND] no engine clips at all");
    }

    int Loaded()
    {
        int n = 0;
        for (int i = 0; i < 8; i++) if (notchClips[i] != null) n++;
        return n;
    }

    int Ramps()
    {
        int n = 0;
        for (int i = 0; i < 7; i++)
        {
            if (upRamp[i] != null) n++;
            if (downRamp[i] != null) n++;
        }
        return n;
    }

    bool LoadSet(string folder)
    {
        bool any = false;
        for (int i = 0; i < 8; i++)
        {
            notchClips[i] = Resources.Load<AudioClip>(folder + "/engine_" + (i + 1));
            if (notchClips[i] != null) any = true;
        }
        for (int i = 0; i < 7; i++)
        {
            upRamp[i] = Resources.Load<AudioClip>(folder + "/up_" + (i + 1));
            downRamp[i] = Resources.Load<AudioClip>(folder + "/down_" + (i + 1));
        }
        if (!any) return false;

        hornStart.clip = Resources.Load<AudioClip>(folder + "/horn_start");
        hornLoop.clip = Resources.Load<AudioClip>(folder + "/horn_loop");
        if (hornStart.clip == null) hornStart.clip = Resources.Load<AudioClip>(folder + "/horn");
        // The synthesised set has one ramp each way rather than one per step.
        if (upRamp[0] == null)
        {
            var up = Resources.Load<AudioClip>(folder + "/engine_up");
            var down = Resources.Load<AudioClip>(folder + "/engine_down");
            for (int i = 0; i < 7; i++)
            {
                if (upRamp[i] == null) upRamp[i] = up;
                if (downRamp[i] == null) downRamp[i] = down;
            }
        }
        rolling.clip = Resources.Load<AudioClip>(folder + "/coach_roll");
        if (rolling.clip == null) rolling.clip = Resources.Load<AudioClip>(folder + "/rolling");
        if (rolling.clip != null)
        {
            rolling.volume = 0f;
            rolling.Play();
        }
        return true;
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
        PlaceOnTheTrain();
        SetNotch(0);
    }

    // He wants the locomotive to be heard from the locomotive. Every source is moved onto the train
    // itself and made 3D, with a linear rolloff from 5 m to 80 m: stand at the platform and the
    // engine is loud, walk past the coaches and it fades out while the coach bed takes over. The
    // listener is on the camera, so distance is real distance.
    void PlaceOnTheTrain()
    {
        if (drive == null || drive.consist == null) return;

        var loco = new GameObject("Loco sound").transform;
        loco.SetParent(drive.consist, false);
        loco.localPosition = new Vector3(0f, 2.5f, 5f);

        var coaches = new GameObject("Coach sound").transform;
        coaches.SetParent(drive.consist, false);
        coaches.localPosition = new Vector3(0f, 2.5f, -140f);

        // The rail joints belong to the coaches: they are the coach wheels going over the joints,
        // and he says the coach is making no rail sound at all. They were on the locomotive, which
        // is where the engine already is.

        engine.transform.SetParent(loco, false);
        transition.transform.SetParent(loco, false);
        hornStart.transform.SetParent(loco, false);
        hornLoop.transform.SetParent(loco, false);
        joints.transform.SetParent(coaches, false);
        rolling.transform.SetParent(coaches, false);

        // The horn stays a horn: it has to carry over everything when he sounds it.
        hornStart.volume = 0.9f;
        hornLoop.volume = 0.9f;
        foreach (var source in new[] { engine, transition, hornStart, hornLoop, joints, rolling })
        {
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 5f;
            source.maxDistance = 80f;
            source.dopplerLevel = 0f;
        }
        Debug.Log("[SOUND] sources placed on the train: engine and horn on the locomotive, coach bed "
                  + "and rail joints on the coaches, 3D with a 5 to 80 m rolloff");
    }

    void Update()
    {
        if (drive == null) return;

        if (drive.notch != lastNotch) SetNotch(drive.notch);

        float speed = Mathf.Abs(drive.speed);
        float load = Mathf.Clamp01(speed / 18f);

        // The coach bed belongs to motion: silent at a standstill, faded in over the first few
        // metres of travel rather than cut in, and out again when the train stops.
        if (rolling != null && rolling.clip != null)
        {
            // In over the first couple of metres rather than the first five: at walking pace the
            // coach should already be the sound of the train.
            float moving = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(speed / 2.5f));
            rolling.volume = rollingVolume * moving;
            rolling.pitch = 0.85f + 0.45f * load;
        }

        if (engine != null)
            engine.pitch = 0.985f + 0.02f * Mathf.Clamp(drive.notch, 0, 8) / 8f + 0.01f * load;

        // Rail joints, counted off the distance rolled rather than a timer.
        jointDistance += Mathf.Abs(drive.speed) * Time.deltaTime;
        if (jointDistance >= railLengthMetres)
        {
            jointDistance -= railLengthMetres;
            if (joints != null && joints.clip != null && speed > 0.3f)
                joints.PlayOneShot(joints.clip, Mathf.Clamp01(0.85f + 0.15f * load));
        }

        UpdateHorn();
    }

    void UpdateHorn()
    {
        if (hornStart == null || hornLoop == null) return;
        if (hornStart.clip == null && hornLoop.clip == null) return;

        if (drive.hornPressed)
        {
            // Two-part horn: the start clip, then the loop underneath it until the button is
            // released, which is how the asset is built.
            if (!hornStart.isPlaying && !hornLoop.isPlaying)
            {
                if (hornStart.clip != null) hornStart.Play();
                if (hornLoop.clip != null) hornLoop.PlayDelayed(hornStart.clip != null ? hornStart.clip.length * 0.55f : 0f);
            }
        }
        else
        {
            if (hornStart.isPlaying) hornStart.Stop();
            if (hornLoop.isPlaying) hornLoop.Stop();
        }
    }

    void SetNotch(int notch)
    {
        int previous = lastNotch;
        lastNotch = notch;
        int index = Mathf.Clamp(notch, 0, 7);

        // The ramp for the exact step: the recorded set has one for every pair of notches.
        if (previous >= 0 && transition != null && previous != notch)
        {
            AudioClip ramp = null;
            if (notch > previous)
            {
                int slot = Mathf.Clamp(notch - 1, 0, 6);
                ramp = upRamp[slot];
            }
            else if (notch < previous)
            {
                int slot = Mathf.Clamp(notch, 0, 6);
                ramp = downRamp[slot];
            }
            if (ramp != null) transition.PlayOneShot(ramp, 0.34f);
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
