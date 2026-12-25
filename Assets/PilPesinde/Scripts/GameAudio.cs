using UnityEngine;

/// <summary>Plays the game's sounds: battery, hit, roll and game over.</summary>
public class GameAudio : MonoBehaviour
{
    public GameManager game;

    [Header("Clips")]
    public AudioClip batteryClip;
    public AudioClip hitClip;
    public AudioClip rollClip;
    public AudioClip gameOverClip;

    [Header("Volumes")]
    [Range(0f, 1f)] public float batteryVolume = 0.3f;
    [Range(0f, 1f)] public float hitVolume = 0.8f;
    [Range(0f, 1f)] public float rollVolume = 0.4f;
    [Range(0f, 1f)] public float gameOverVolume = 0.2f;

    [Header("Variation")]
    [Range(0f, 0.3f), Tooltip("How far the pitch of repeated sounds may drift up or down.")]
    public float pitchVariation = 0.05f;
    [Tooltip("Seconds between the last hit and the game over sound, so they don't blur together.")]
    public float gameOverDelay = 0.3f;

    // Pitch belongs to the source, so sounds take turns on a few sources and never bend each other.
    readonly AudioSource[] sources = new AudioSource[4];
    int nextSource;
    AudioSource gameOverSource;

    void Awake()
    {
        for (int i = 0; i < sources.Length; i++) sources[i] = AddSource();
        gameOverSource = AddSource();

        // The clips are not preloaded by their import settings, which would make the first play late.
        foreach (var clip in new[] { batteryClip, hitClip, rollClip, gameOverClip }) clip.LoadAudioData();
    }

    void OnEnable()
    {
        game.RoundStarted += StopGameOver;
        game.BatteryPicked += PlayBattery;
        game.RobotHit += PlayHit;
        game.RoundEnded += PlayGameOver;
        game.robot.RollStarted += PlayRoll;
    }

    void OnDisable()
    {
        game.RoundStarted -= StopGameOver;
        game.BatteryPicked -= PlayBattery;
        game.RobotHit -= PlayHit;
        game.RoundEnded -= PlayGameOver;
        if (game.robot != null) game.robot.RollStarted -= PlayRoll;
    }

    void PlayBattery() => Play(batteryClip, batteryVolume);
    void PlayHit() => Play(hitClip, hitVolume);
    void PlayRoll() => Play(rollClip, rollVolume);

    void PlayGameOver()
    {
        gameOverSource.clip = gameOverClip;
        gameOverSource.volume = gameOverVolume;
        gameOverSource.PlayDelayed(gameOverDelay);
    }

    /// <summary>Also cancels a game over sound that is still waiting for its delay.</summary>
    void StopGameOver() => gameOverSource.Stop();

    void Play(AudioClip clip, float volume)
    {
        var source = sources[nextSource];
        nextSource = (nextSource + 1) % sources.Length;
        source.pitch = 1f + Random.Range(-pitchVariation, pitchVariation);
        source.PlayOneShot(clip, volume);
    }

    AudioSource AddSource()
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        return source;
    }
}
