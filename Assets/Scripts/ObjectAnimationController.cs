using System.Collections;
using UnityEngine;

/// <summary>
/// ObjectAnimationController — Controla animações de forma mais detalhada.
/// Coloca no mesmo GameObject que o ARObject3D (ou num filho com Animator).
/// 
/// Permite: loops, sequências, animações baseadas em tempo, etc.
/// </summary>
[RequireComponent(typeof(Animator))]
public class ObjectAnimationController : MonoBehaviour
{
    [Header("Animações Disponíveis")]
    public string[] availableAnimations;

    [Header("Auto-play")]
    public bool playOnStart = true;
    public string startAnimation = "Idle";

    [Header("Sequência Automática")]
    public bool useAnimationSequence = false;
    public string[] animationSequence;
    public float[] sequenceDelays; // tempo entre cada animação
    private int sequenceIndex = 0;
    private Coroutine sequenceCoroutine;

    private Animator animator;

    void Awake()
    {
        animator = GetComponent<Animator>();
    }

    void Start()
    {
        if (playOnStart && !string.IsNullOrEmpty(startAnimation))
            PlayAnimation(startAnimation);

        if (useAnimationSequence && animationSequence != null && animationSequence.Length > 0)
            sequenceCoroutine = StartCoroutine(PlaySequence());
    }

    // ─── Métodos Públicos ─────────────────────────────────────────────────────

    public void PlayAnimation(string animName)
    {
        if (animator == null) return;
        animator.SetTrigger(animName);
        Debug.Log($"[AnimController] Trigger: {animName}");
    }

    public void SetBool(string paramName, bool value)
    {
        if (animator != null) animator.SetBool(paramName, value);
    }

    public void SetFloat(string paramName, float value)
    {
        if (animator != null) animator.SetFloat(paramName, value);
    }

    public void SetInt(string paramName, int value)
    {
        if (animator != null) animator.SetInteger(paramName, value);
    }

    /// <summary>
    /// Para usar com botões UI — recebe o índice no array availableAnimations.
    /// </summary>
    public void PlayByIndex(int index)
    {
        if (availableAnimations != null && index < availableAnimations.Length)
            PlayAnimation(availableAnimations[index]);
    }

    // ─── Sequência ────────────────────────────────────────────────────────────

    private IEnumerator PlaySequence()
    {
        while (true)
        {
            string anim = animationSequence[sequenceIndex % animationSequence.Length];
            float delay = (sequenceDelays != null && sequenceIndex < sequenceDelays.Length)
                ? sequenceDelays[sequenceIndex]
                : 2f;

            PlayAnimation(anim);
            sequenceIndex++;
            yield return new WaitForSeconds(delay);
        }
    }

    // ─── Animações de Transformação ───────────────────────────────────────────

    public void SpinOnce(float duration = 1f)
    {
        StartCoroutine(SpinRoutine(duration));
    }

    private IEnumerator SpinRoutine(float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            transform.Rotate(Vector3.up, 360f * Time.deltaTime / duration);
            yield return null;
        }
    }

    public void BounceScale(float intensity = 0.2f, float duration = 0.3f)
    {
        StartCoroutine(BounceRoutine(intensity, duration));
    }

    private IEnumerator BounceRoutine(float intensity, float duration)
    {
        Vector3 original = transform.localScale;
        Vector3 target = original * (1f + intensity);

        float half = duration * 0.5f;
        float elapsed = 0;

        while (elapsed < half)
        {
            elapsed += Time.deltaTime;
            transform.localScale = Vector3.Lerp(original, target, elapsed / half);
            yield return null;
        }
        elapsed = 0;
        while (elapsed < half)
        {
            elapsed += Time.deltaTime;
            transform.localScale = Vector3.Lerp(target, original, elapsed / half);
            yield return null;
        }
        transform.localScale = original;
    }
}
