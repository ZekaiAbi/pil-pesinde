using UnityEngine;

/// <summary>Puts a shield battery in the arena every now and then, one at a time.</summary>
public class ShieldSpawner : MonoBehaviour
{
    public GameManager game;
    public ShieldBattery shieldBatteryPrefab;
    [Tooltip("Shortest and longest wait, in seconds, from the start of the round.")]
    public Vector2 firstDelay = new Vector2(8f, 12f);
    [Tooltip("Shortest and longest wait after the previous one was taken or vanished.")]
    public Vector2 nextDelay = new Vector2(12f, 18f);

    ShieldBattery current;
    float timer;

    void OnEnable()
    {
        game.RoundStarted += ResetRound;
    }

    void OnDisable()
    {
        game.RoundStarted -= ResetRound;
    }

    void ResetRound()
    {
        if (current != null) Destroy(current.gameObject);
        current = null;
        timer = Random.Range(firstDelay.x, firstDelay.y);
        game.robot.shield.Clear();
    }

    void Update()
    {
        if (!game.IsPlaying || current != null) return;
        timer -= Time.deltaTime;
        if (timer <= 0f) TrySpawn();
    }

    /// <summary>Tries one random spot; if it is taken, the next frame tries another.</summary>
    void TrySpawn()
    {
        float limit = game.arenaHalfSize - 1f;
        var position = new Vector3(Random.Range(-limit, limit), 0f, Random.Range(-limit, limit));
        if (!IsFree(position)) return;
        current = Instantiate(shieldBatteryPrefab, position, Quaternion.identity);
        game.ShieldPickup = current.transform;
        timer = Random.Range(nextDelay.x, nextDelay.y);
    }

    bool IsFree(Vector3 position)
    {
        if (Vector3.Distance(position, game.robot.transform.position) < 3f) return false;
        foreach (var battery in game.Batteries)
            if (Vector3.Distance(position, battery.transform.position) < 2f) return false;
        return true;
    }
}
