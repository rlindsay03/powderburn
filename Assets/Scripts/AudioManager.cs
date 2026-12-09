using UnityEngine;

public class AudioManager : MonoBehaviour
{
    [Header("References")]
    public BoardController board;
    public ScoreManager score;
    public RunManager run;
    public RescueDrone rescue;

    [Header("Music (plays as a playlist, random start)")]
    public AudioClip[] musicTracks;
    [Range(0f, 1f)] public float musicVolume = 0.45f;

    [Header("Loops")]
    public AudioClip windLoop;
    public AudioClip carveLoop;
    public AudioClip boostLoop;
    public AudioClip droneLoop;
    [Range(0f, 1f)] public float loopVolume = 0.6f;

    [Header("One-shots")]
    public AudioClip jump;
    public AudioClip land;
    public AudioClip crash;
    public AudioClip ring;
    public AudioClip countdownBeep;
    public AudioClip go;
    public AudioClip finish;
    [Range(0f, 1f)] public float sfxVolume = 0.8f;

    [Header("Trick Riffs (guitar stingers)")]
    public AudioClip[] riffSmall;
    public AudioClip[] riffMedium;
    public AudioClip[] riffBig;
    public int mediumRiffPoints = 1000;
    public int bigRiffPoints = 4000;

    [Header("Announcer (optional)")]
    public AudioClip[] announcerBigTrick;
    public AudioClip announcerWipeout;
    public AudioClip announcerGold;
    [Range(0f, 1f)] public float announcerVolume = 1f;

    AudioSource musicSrc, sfxSrc, ringSrc, voiceSrc, windSrc, carveSrc, boostSrc, droneSrc;
    float ringPitch = 1f, lastRingTime = -99f;
    int trackIndex;

    void Awake()
    {
        musicSrc = MakeSource(null, false, musicVolume);
        sfxSrc = MakeSource(null, false, 1f);
        ringSrc = MakeSource(null, false, 1f);
        voiceSrc = MakeSource(null, false, 1f);
        windSrc = MakeSource(windLoop, true, 0f);
        carveSrc = MakeSource(carveLoop, true, 0f);
        boostSrc = MakeSource(boostLoop, true, 0f);
        droneSrc = MakeSource(droneLoop, true, 0f);

        if (musicTracks != null && musicTracks.Length > 0)
        {
            trackIndex = Random.Range(0, musicTracks.Length);
            musicSrc.clip = musicTracks[trackIndex];
            musicSrc.Play();
        }
    }

    void OnEnable()
    {
        board.OnJump += HandleJump;
        board.OnLand += HandleLand;
        score.OnTrickScored += HandleScored;
        score.OnPenalty += HandlePenalty;
        if (run != null)
        {
            run.OnCountdownTick += HandleTick;
            run.OnGo += HandleGo;
            run.OnFinish += HandleFinish;
        }
    }

    void OnDisable()
    {
        board.OnJump -= HandleJump;
        board.OnLand -= HandleLand;
        score.OnTrickScored -= HandleScored;
        score.OnPenalty -= HandlePenalty;
        if (run != null)
        {
            run.OnCountdownTick -= HandleTick;
            run.OnGo -= HandleGo;
            run.OnFinish -= HandleFinish;
        }
    }

    void Update()
    {
        float dt = Time.deltaTime;

        if (!AudioListener.pause && musicTracks != null && musicTracks.Length > 0 && !musicSrc.isPlaying)
        {
            trackIndex = (trackIndex + 1) % musicTracks.Length;
            musicSrc.clip = musicTracks[trackIndex];
            musicSrc.Play();
        }

        float speed01 = Mathf.InverseLerp(0f, board.boostMaxSpeed, board.Speed);

        Fade(windSrc, loopVolume * speed01, dt);
        windSrc.pitch = Mathf.Lerp(0.8f, 1.4f, speed01);

        bool carving = board.enabled && board.IsGrounded && !board.IsCrashed;
        Fade(carveSrc, carving ? loopVolume * Mathf.Lerp(0.2f, 1f, speed01) : 0f, dt);

        Fade(boostSrc, board.IsBoosting ? loopVolume : 0f, dt);
        Fade(droneSrc, rescue != null && rescue.Active ? loopVolume : 0f, dt);
    }

    void HandleJump() => Play(jump, sfxVolume);

    void HandleLand(float airTime) => Play(land, sfxVolume * Mathf.Clamp(airTime, 0.4f, 1f));

    void HandleScored(string label, int points, int multiplier)
    {
        if (label.StartsWith("RING"))
        {
            ringPitch = Time.time - lastRingTime < 3f ? Mathf.Min(ringPitch + 0.08f, 1.6f) : 1f;
            lastRingTime = Time.time;
            if (ring != null)
            {
                ringSrc.pitch = ringPitch;
                ringSrc.PlayOneShot(ring, sfxVolume);
            }
            return;
        }

        if (points >= bigRiffPoints)
        {
            Play(Pick(riffBig), sfxVolume);
            Say(Pick(announcerBigTrick));
        }
        else if (points >= mediumRiffPoints) Play(Pick(riffMedium), sfxVolume);
        else Play(Pick(riffSmall), sfxVolume);
    }

    void HandlePenalty(int amount)
    {
        Play(crash, sfxVolume);
        Say(announcerWipeout);
    }

    void HandleTick(int n) => Play(countdownBeep, sfxVolume);
    void HandleGo() => Play(go, sfxVolume);

    void HandleFinish(bool gold)
    {
        Play(finish, sfxVolume);
        if (gold) Say(announcerGold);
    }

    // helpers

    AudioSource MakeSource(AudioClip clip, bool loop, float volume)
    {
        AudioSource s = gameObject.AddComponent<AudioSource>();
        s.clip = clip;
        s.loop = loop;
        s.volume = volume;
        s.playOnAwake = false;
        s.spatialBlend = 0f;
        if (clip != null && loop) s.Play();
        return s;
    }

    void Play(AudioClip clip, float volume)
    {
        if (clip != null) sfxSrc.PlayOneShot(clip, volume);
    }

    void Say(AudioClip clip)
    {
        if (clip == null) return;
        voiceSrc.Stop();
        voiceSrc.PlayOneShot(clip, announcerVolume);
    }

    static AudioClip Pick(AudioClip[] clips)
    {
        return clips != null && clips.Length > 0 ? clips[Random.Range(0, clips.Length)] : null;
    }

    static void Fade(AudioSource s, float target, float dt)
    {
        s.volume = Mathf.MoveTowards(s.volume, target, dt * 2f);
    }
}