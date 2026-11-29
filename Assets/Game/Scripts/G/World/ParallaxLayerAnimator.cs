using UnityEngine;

/// <summary>
/// Анимирует <see cref="ParallaxLayer.Offset"/>: авто-прокрутка, покачивание, кривая.
/// Клиентская визуальная составляющая — не синхронизируется по сети.
/// </summary>
[RequireComponent(typeof(ParallaxLayer))]
[DisallowMultipleComponent]
public class ParallaxLayerAnimator : MonoBehaviour
{
    public enum Mode
    {
        LinearHorizontal,
        LinearVertical,
        SineHorizontal,
        SineVertical,
        CurveHorizontal,
        CurveVertical
    }

    [Header("Цель")]
    [Tooltip("Если не задано — будет взят ParallaxLayer на этом же объекте.")]
    [SerializeField] private ParallaxLayer target;

    [Header("Режим")]
    [SerializeField] private Mode mode = Mode.LinearHorizontal;

    [Tooltip("Linear — единиц/сек. Sine — частота (рад/сек). Curve — скорость прохода по кривой (1/сек).")]
    [SerializeField] private float speed = 0.5f;

    [Tooltip("Амплитуда для Sine / Curve. Не используется в Linear.")]
    [SerializeField] private float amplitude = 1f;

    [Tooltip("Кривая смещения по нормализованному времени [0..1].")]
    [SerializeField] private AnimationCurve curve = AnimationCurve.EaseInOut(0f, -1f, 1f, 1f);

    [Tooltip("Зацикливать проход по кривой.")]
    [SerializeField] private bool loopCurve = true;

    [Header("Опции")]
    [Tooltip("Сглаживание изменения (0 — без сглаживания).")]
    [Range(0f, 0.99f)]
    [SerializeField] private float smoothing = 0f;

    [Tooltip("Для Linear-режимов: периодически сбрасывать смещение (в мировых единицах). " +
             "0 — не сбрасывать. Установите равным периоду тайла (tileWidth * tiles), " +
             "если визуал бесшовный, чтобы избежать роста float-погрешности на длинной сессии.")]
    [SerializeField] private float wrapAfter = 0f;

    private Vector3 baseOffset;
    private Vector3 currentAnimOffset;
    private float time;

    private void Awake()
    {
        if (target == null) target = GetComponent<ParallaxLayer>();
        if (target != null) baseOffset = target.Offset;
    }

    private void Update()
    {
        if (target == null) return;

        time += Time.deltaTime;

        Vector3 anim = ComputeAnimation();

        if (smoothing > 0f)
        {
            // frame-rate независимое сглаживание
            float k = 1f - Mathf.Pow(1f - smoothing, Time.deltaTime * 60f);
            currentAnimOffset = Vector3.Lerp(currentAnimOffset, anim, k);
        }
        else
        {
            currentAnimOffset = anim;
        }

        target.Offset = baseOffset + currentAnimOffset;
    }

    private Vector3 ComputeAnimation()
    {
        Vector3 v = Vector3.zero;

        switch (mode)
        {
            case Mode.LinearHorizontal:
                v.x = time * speed;
                if (wrapAfter > 0f) v.x = Mathf.Repeat(v.x, wrapAfter);
                break;

            case Mode.LinearVertical:
                v.y = time * speed;
                if (wrapAfter > 0f) v.y = Mathf.Repeat(v.y, wrapAfter);
                break;

            case Mode.SineHorizontal:
                v.x = Mathf.Sin(time * speed) * amplitude;
                break;

            case Mode.SineVertical:
                v.y = Mathf.Sin(time * speed) * amplitude;
                break;

            case Mode.CurveHorizontal:
                {
                    float t = loopCurve
                        ? Mathf.Repeat(time * speed, 1f)
                        : Mathf.Clamp01(time * speed);
                    v.x = curve.Evaluate(t) * amplitude;
                    break;
                }

            case Mode.CurveVertical:
                {
                    float t = loopCurve
                        ? Mathf.Repeat(time * speed, 1f)
                        : Mathf.Clamp01(time * speed);
                    v.y = curve.Evaluate(t) * amplitude;
                    break;
                }
        }

        return v;
    }

    /// <summary>Сброс анимации к базовому offset.</summary>
    public void ResetAnimation()
    {
        time = 0f;
        currentAnimOffset = Vector3.zero;
        if (target != null) target.Offset = baseOffset;
    }

    /// <summary>Пересобрать базовый offset (если он был изменён извне).</summary>
    public void RebaseOffset()
    {
        if (target != null) baseOffset = target.Offset - currentAnimOffset;
    }
}