using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

/// <summary>Everything that only changes how the game looks: bursts, shake, red flash and HUD animation.</summary>
public class GameEffects : MonoBehaviour
{
    public CameraRig cameraRig;
    [Tooltip("Red post-processing volume, faded in when the robot is hit.")]
    public Volume damageVolume;
    public ParticleSystem pickupBurstPrefab;
    public ParticleSystem hitBurstPrefab;

    [Header("HUD")]
    public RectTransform scorePunch;
    public Graphic scoreGraphic;
    public Color scoreFlashColor = new Color(0.75f, 1f, 0.35f);
    public Image[] lifeIcons;
    public Color lifeColor = new Color(1f, 0.33f, 0.33f);
    public Color lostLifeColor = new Color(1f, 1f, 1f, 0.16f);
    public RectTransform gameOverCard;

    [Header("Timing")]
    public float punchDuration = 0.35f;
    public float punchScale = 0.5f;
    public float flashDuration = 0.6f;
    public float cardPopDuration = 0.35f;

    Color scoreColor;
    float punchTimer;
    float flashTimer;
    float cardTimer;
    float lifeTimer;
    int lostIcon = -1;

    void Awake()
    {
        scoreColor = scoreGraphic.color;
    }

    public void ResetEffects(int lives)
    {
        punchTimer = flashTimer = cardTimer = lifeTimer = 0f;
        lostIcon = -1;
        ShowLives(lives);
        cameraRig.ResetRig();
        Apply();
    }

    public void BatteryCollected(Vector3 position)
    {
        Instantiate(pickupBurstPrefab, position + Vector3.up * 0.7f, Quaternion.identity);
        punchTimer = punchDuration;
    }

    public void RobotHit(Vector3 position, int livesLeft)
    {
        Instantiate(hitBurstPrefab, position + Vector3.up * 0.8f, Quaternion.identity);
        cameraRig.Shake();
        flashTimer = flashDuration;
        lostIcon = livesLeft;
        lifeTimer = punchDuration;
        ShowLives(livesLeft);
    }

    public void GameOverShown()
    {
        cardTimer = cardPopDuration;
    }

    void ShowLives(int lives)
    {
        for (int i = 0; i < lifeIcons.Length; i++)
        {
            lifeIcons[i].color = i < lives ? lifeColor : lostLifeColor;
            lifeIcons[i].rectTransform.localScale = Vector3.one;
        }
    }

    void Update()
    {
        punchTimer = Mathf.Max(0f, punchTimer - Time.deltaTime);
        flashTimer = Mathf.Max(0f, flashTimer - Time.deltaTime);
        cardTimer = Mathf.Max(0f, cardTimer - Time.deltaTime);
        lifeTimer = Mathf.Max(0f, lifeTimer - Time.deltaTime);
        Apply();
    }

    void Apply()
    {
        float punch = Bump(punchTimer / punchDuration);
        scorePunch.localScale = Vector3.one * (1f + punch * punchScale);
        scoreGraphic.color = Color.Lerp(scoreColor, scoreFlashColor, punch);

        float flash = flashTimer / flashDuration;
        damageVolume.weight = flash * flash * (3f - 2f * flash);

        if (lostIcon >= 0 && lostIcon < lifeIcons.Length)
            lifeIcons[lostIcon].rectTransform.localScale = Vector3.one * (1f + Bump(lifeTimer / punchDuration) * 0.6f);

        // Overshoots a little before settling at full size.
        float t = 1f - cardTimer / cardPopDuration;
        gameOverCard.localScale = Vector3.one * (Mathf.Lerp(0.6f, 1f, t) + Mathf.Sin(t * Mathf.PI) * 0.12f);
    }

    /// <summary>0 at both ends of the countdown, 1 shortly after it starts.</summary>
    static float Bump(float remaining)
    {
        float t = 1f - Mathf.Clamp01(remaining);
        return Mathf.Sin(Mathf.Sqrt(t) * Mathf.PI);
    }
}
