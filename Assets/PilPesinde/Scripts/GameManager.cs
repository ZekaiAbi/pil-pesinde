using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>Runs the title screen, pause and the round: score, lives, barrel and battery spawning, game over and restart.</summary>
public class GameManager : MonoBehaviour
{
    [Header("References")]
    public RobotController robot;
    public Barrel barrelPrefab;
    public Battery batteryPrefab;
    public Text scoreText;
    public GameEffects effects;
    public GameObject gameOverPanel;
    public Text finalScoreText;
    public GameObject startPanel;
    public GameObject pausePanel;

    [Header("Arena")]
    [Tooltip("Distance from the centre to an edge of the square arena.")]
    public float arenaHalfSize = 8f;
    [Tooltip("How far outside the edge barrels appear, so the player sees them coming.")]
    public float barrelStartMargin = 1.5f;

    [Header("Rules")]
    public int startLives = 3;
    public int maxBatteries = 3;
    public float batteryInterval = 1.5f;
    [Tooltip("Seconds after game over before Space restarts, so a late roll press doesn't skip the score.")]
    public float restartDelay = 0.6f;

    [Header("Barrels")]
    public float firstBarrelInterval = 1.8f;
    public float fastestBarrelInterval = 0.7f;
    [Tooltip("Seconds until barrels come at the fastest rate.")]
    public float rampDuration = 90f;
    public float minBarrelSpeed = 4f;
    public float maxBarrelSpeed = 6.5f;
    [Range(0f, 1f), Tooltip("Share of barrels aimed at the robot's current position.")]
    public float aimedBarrelChance = 0.35f;

    public int Score { get; private set; }
    public int Lives { get; private set; }
    public bool IsGameOver { get; private set; }
    /// <summary>True while the player is in control and barrels and batteries appear.</summary>
    public bool IsPlaying => hasStarted && !IsPaused && !IsGameOver;
    public bool IsPaused { get; private set; }

    // Sound, shield and other extras listen to these instead of being called from here.
    public event System.Action RoundStarted;
    public event System.Action BatteryPicked;
    public event System.Action RobotHit;
    public event System.Action RoundEnded;

    /// <summary>A shield battery lying in the arena, or null. New batteries keep away from it.</summary>
    public Transform ShieldPickup { get; set; }

    public IReadOnlyList<Battery> Batteries => batteries;
    public IReadOnlyList<Barrel> Barrels => barrels;

    readonly List<Battery> batteries = new List<Battery>();
    readonly List<Barrel> barrels = new List<Barrel>();
    float elapsed;
    float barrelTimer;
    float batteryTimer;
    float gameOverTime;
    bool hasStarted;
    float timeScaleBeforePause = 1f;

    void Start()
    {
        // The arena waits behind the title screen until Enter is pressed.
        ResetRound();
        startPanel.SetActive(true);
    }

    void OnDisable()
    {
        // The time scale outlives the scene, so never leave it at zero.
        if (IsPaused) Time.timeScale = timeScaleBeforePause;
    }

    void Update()
    {
        var keyboard = Keyboard.current;
        if (!hasStarted)
        {
            if (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame))
                StartRound();
            return;
        }

        if (IsGameOver)
        {
            bool spaceReady = Time.time - gameOverTime >= restartDelay;
            if (keyboard != null && (spaceReady && keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame))
                StartRound();
            return;
        }

        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) SetPaused(!IsPaused);
        if (IsPaused) return;

        elapsed += Time.deltaTime;

        barrelTimer -= Time.deltaTime;
        if (barrelTimer <= 0f)
        {
            SpawnBarrel();
            barrelTimer = Mathf.Lerp(firstBarrelInterval, fastestBarrelInterval, elapsed / rampDuration);
        }

        if (batteries.Count < maxBatteries)
        {
            batteryTimer -= Time.deltaTime;
            if (batteryTimer <= 0f)
            {
                SpawnBattery();
                batteryTimer = batteryInterval;
            }
        }
    }

    void StartRound()
    {
        ResetRound();
        hasStarted = true;
        startPanel.SetActive(false);
        RoundStarted?.Invoke();
    }

    void SetPaused(bool paused)
    {
        pausePanel.SetActive(paused);
        if (IsPaused == paused) return;
        IsPaused = paused;
        if (paused) timeScaleBeforePause = Time.timeScale;
        Time.timeScale = paused ? 0f : timeScaleBeforePause;
    }

    void ResetRound()
    {
        SetPaused(false);
        foreach (var barrel in barrels) Destroy(barrel.gameObject);
        foreach (var battery in batteries) Destroy(battery.gameObject);
        barrels.Clear();
        batteries.Clear();

        Score = 0;
        Lives = startLives;
        IsGameOver = false;
        elapsed = 0f;
        barrelTimer = firstBarrelInterval;
        batteryTimer = 0f;
        robot.ResetRobot();
        gameOverPanel.SetActive(false);
        effects.ResetEffects(Lives);
        RefreshHud();
    }

    public void CollectBattery(Battery battery)
    {
        if (IsGameOver || !batteries.Remove(battery)) return;
        effects.BatteryCollected(battery.transform.position);
        Destroy(battery.gameObject);
        Score++;
        RefreshHud();
        BatteryPicked?.Invoke();
    }

    public void LoseLife()
    {
        if (IsGameOver) return;
        Lives--;
        effects.RobotHit(robot.transform.position, Lives);
        RobotHit?.Invoke();
        if (Lives > 0) return;

        IsGameOver = true;
        gameOverTime = Time.time;
        finalScoreText.text = "Puan: " + Score;
        gameOverPanel.SetActive(true);
        effects.GameOverShown();
        RoundEnded?.Invoke();
    }

    public void RemoveBarrel(Barrel barrel)
    {
        barrels.Remove(barrel);
        barrel.ReleaseDust();
        Destroy(barrel.gameObject);
    }

    void SpawnBarrel()
    {
        Vector3[] directions = { Vector3.forward, Vector3.back, Vector3.left, Vector3.right };
        Vector3 direction = directions[Random.Range(0, directions.Length)];
        Vector3 side = Vector3.Cross(Vector3.up, direction);

        float laneLimit = arenaHalfSize - 0.8f;
        float lane = Random.value < aimedBarrelChance
            ? Vector3.Dot(robot.transform.position, side)
            : Random.Range(-laneLimit, laneLimit);
        lane = Mathf.Clamp(lane, -laneLimit, laneLimit);

        float startDistance = arenaHalfSize + barrelStartMargin;
        var barrel = Instantiate(barrelPrefab);
        barrel.Launch(this, side * lane - direction * startDistance, direction,
            Random.Range(minBarrelSpeed, maxBarrelSpeed), startDistance * 2f);
        barrels.Add(barrel);
    }

    void SpawnBattery()
    {
        float limit = arenaHalfSize - 1f;
        Vector3 position = Vector3.zero;
        for (int attempt = 0; attempt < 20; attempt++)
        {
            position = new Vector3(Random.Range(-limit, limit), 0f, Random.Range(-limit, limit));
            if (IsFree(position)) break;
        }
        batteries.Add(Instantiate(batteryPrefab, position, Quaternion.identity));
    }

    bool IsFree(Vector3 position)
    {
        if (Vector3.Distance(position, robot.transform.position) < 3f) return false;
        if (ShieldPickup != null && Vector3.Distance(position, ShieldPickup.position) < 2f) return false;
        foreach (var battery in batteries)
            if (Vector3.Distance(position, battery.transform.position) < 2f) return false;
        return true;
    }

    void RefreshHud()
    {
        scoreText.text = Score.ToString();
    }
}
