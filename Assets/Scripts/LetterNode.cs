using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

public class LetterNode : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, IInitializePotentialDragHandler
{
    public char myLetter;
    private InputController controller;

    private float baseScale = 1f;
    private float currentScale = 1f;
    private float targetScale = 1f;
    private float currentTilt = 0f;
    private float targetTilt = 0f;
    private bool isSelected;
    private bool isShuffling;
    private bool isIntroAnimating;
    private float breathPhase;
    private Coroutine introRoutine;

    public void Setup(char letter, InputController ctrl, float nodeScale = 1f, float phaseOffset = 0f)
    {
        myLetter = letter;
        controller = ctrl;
        baseScale = nodeScale;
        currentScale = nodeScale;
        targetScale = nodeScale;
        breathPhase = phaseOffset;
        isSelected = false;
        isShuffling = false;
        currentTilt = 0f;
        targetTilt = 0f;
        transform.localScale = Vector3.one * nodeScale;
        transform.localRotation = Quaternion.identity;
    }

    public void PlayIntroPop(float delay)
    {
        if (!gameObject.activeInHierarchy) return;
        if (introRoutine != null) StopCoroutine(introRoutine);
        introRoutine = StartCoroutine(IntroPopRoutine(delay));
    }

    IEnumerator IntroPopRoutine(float delay)
    {
        isIntroAnimating = true;
        transform.localScale = Vector3.zero;
        if (delay > 0f) yield return new WaitForSeconds(delay);

        float elapsed = 0f;
        const float dur = 0.22f;
        while (elapsed < dur)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / dur);
            float mult = t < 0.68f
                ? Mathf.Lerp(0.15f, 1.18f, t / 0.68f)
                : Mathf.Lerp(1.18f, 1f, (t - 0.68f) / 0.32f);
            currentScale = baseScale * mult;
            transform.localScale = Vector3.one * currentScale;
            yield return null;
        }
        currentScale = baseScale;
        targetScale = baseScale;
        transform.localScale = Vector3.one * baseScale;
        isIntroAnimating = false;
        introRoutine = null;
    }

    public void SetShuffling(bool shuffling)
    {
        isShuffling = shuffling;
        if (!shuffling)
        {
            currentScale = baseScale;
            targetScale = baseScale;
            currentTilt = 0f;
            targetTilt = 0f;
            transform.localRotation = Quaternion.identity;
        }
    }

    public void SetSelectedVisual(bool selected, float nodeScale, int orderIndex)
    {
        baseScale = nodeScale;
        isSelected = selected;
        if (selected)
        {
            // Immediate overshoot impulse that eases smoothly down toward 1.15x
            currentScale = baseScale * 1.24f;
            targetScale = baseScale * 1.15f;
            targetTilt = (orderIndex % 2 == 0) ? 5.2f : -5.2f;
        }
        else
        {
            targetScale = baseScale;
            targetTilt = 0f;
        }
        if (isIntroAnimating)
        {
            if (introRoutine != null) StopCoroutine(introRoutine);
            introRoutine = null;
            isIntroAnimating = false;
        }
        transform.localScale = Vector3.one * currentScale;
    }

    void Update()
    {
        if (isIntroAnimating || isShuffling) return;

        float dt = Time.unscaledDeltaTime;
        float desiredScale = targetScale;
        if (!isSelected)
        {
            // Subtle artisanal idle breathing so wheel letters feel tactile and alive
            desiredScale *= 1f + 0.014f * Mathf.Sin(Time.unscaledTime * 2.1f + breathPhase);
        }

        currentScale = Mathf.Lerp(currentScale, desiredScale, Mathf.Min(1f, dt * 18f));
        currentTilt = Mathf.Lerp(currentTilt, targetTilt, Mathf.Min(1f, dt * 16f));

        transform.localScale = Vector3.one * currentScale;
        transform.localRotation = Quaternion.Euler(0f, 0f, currentTilt);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (controller != null) controller.StartSelecting(this, eventData);
    }

    public void OnInitializePotentialDrag(PointerEventData eventData)
    {
        eventData.useDragThreshold = false;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (controller != null) controller.DragSelecting(eventData);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (controller != null) controller.FinishSelecting(eventData);
    }
}
