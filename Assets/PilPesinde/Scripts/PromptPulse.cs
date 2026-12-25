using UnityEngine;

/// <summary>Gently grows and shrinks a HUD prompt, also while the game's time stands still.</summary>
public class PromptPulse : MonoBehaviour
{
    public float amount = 0.03f;
    [Tooltip("Pulses per second.")]
    public float rate = 0.7f;

    void Update()
    {
        float wave = Mathf.Sin(Time.unscaledTime * rate * 2f * Mathf.PI);
        transform.localScale = Vector3.one * (1f + wave * amount);
    }
}
