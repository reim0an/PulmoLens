using UnityEngine;
using System.Collections;

public class LungPartHighlight : MonoBehaviour
{
    [Header("Renderer Target")]
    public Renderer targetRenderer;

    [Header("Blink Settings")]
    public float blinkSpeed = 4f;
    public Color blinkColor = Color.red;
    public float blinkIntensity = 1f;

    private MaterialPropertyBlock propertyBlock;
    private Coroutine blinkRoutine;
    private bool isBlinking = false;
    private bool resumeBlinkOnEnable = false;

    private static readonly int BlinkColorID = Shader.PropertyToID("_BlinkColor");
    private static readonly int BlinkStrengthID = Shader.PropertyToID("_BlinkStrength");

    private void Awake()
    {
        if (targetRenderer == null)
            targetRenderer = GetComponent<Renderer>();

        propertyBlock = new MaterialPropertyBlock();
    }

    private void OnDisable()
    {
        resumeBlinkOnEnable = isBlinking;

        if (blinkRoutine != null)
        {
            StopCoroutine(blinkRoutine);
            blinkRoutine = null;
        }

        if (targetRenderer != null)
        {
            targetRenderer.GetPropertyBlock(propertyBlock);
            propertyBlock.SetFloat(BlinkStrengthID, 0f);
            targetRenderer.SetPropertyBlock(propertyBlock);
        }
    }

    private void OnEnable()
    {
        if (resumeBlinkOnEnable)
        {
            resumeBlinkOnEnable = false;
            StartBlinking();
        }
    }

    public void StartBlinking()
    {
        if (targetRenderer == null)
        {
            Debug.LogWarning(name + ": targetRenderer is NULL");
            return;
        }

        StopBlinking();

        isBlinking = true;
        blinkRoutine = StartCoroutine(BlinkRoutine());
        Debug.Log(name + ": StartBlinking()");
    }

    public void StopBlinking()
    {
        isBlinking = false;

        if (blinkRoutine != null)
        {
            StopCoroutine(blinkRoutine);
            blinkRoutine = null;
        }

        if (targetRenderer != null)
        {
            targetRenderer.GetPropertyBlock(propertyBlock);
            propertyBlock.SetFloat(BlinkStrengthID, 0f);
            targetRenderer.SetPropertyBlock(propertyBlock);
        }

        Debug.Log(name + ": StopBlinking()");
    }

    private IEnumerator BlinkRoutine()
    {
        while (isBlinking)
        {
            if (targetRenderer != null)
            {
                float pulse = (Mathf.Sin(Time.time * blinkSpeed) + 1f) * 0.5f;
                float strength = pulse * blinkIntensity;

                targetRenderer.GetPropertyBlock(propertyBlock);
                propertyBlock.SetColor(BlinkColorID, blinkColor);
                propertyBlock.SetFloat(BlinkStrengthID, strength);
                targetRenderer.SetPropertyBlock(propertyBlock);
            }

            yield return null;
        }
    }

    public bool IsBlinking()
    {
        return isBlinking;
    }
}