using UnityEngine;
using UnityEngine.UI;

public class UINoteController : MonoBehaviour
{
    public float TargetHitTime { get; private set; }
    [SerializeField] private Image _image;

    [Header("Timing Variables")]
    [SerializeField] private float PreBeatsVisualTime = 500;
    [SerializeField] private float MsTilDestruction = 300;

    [Header("Scale Boundaries")]
    [SerializeField] private float startingScaleRatio = 4.0f;
    [SerializeField] private float startingScale = 4.0f;
    [SerializeField] private float targetScale = 1.0f;

    [Header("Fade Boundaries")]
    [SerializeField] private float maxOpacity = 0.5f;
    [SerializeField] private float fadeDurationProgress = 0.2f;

    private void Start()
    {
        GameManager.EndBattle += Cancel;
        GameManager.ResetGameState += Cancel;
    }

    public void Initialize(Transform target, float hitTime)
    {
        TargetHitTime = hitTime;
        transform.position = target.position;
        targetScale = target.localScale.x;
        startingScale = targetScale * startingScaleRatio;
        Color color = _image.color;
        color.a = 0f;
        _image.color = color;
    }

    public float GetProgress()
    {
        float timeRemaining = TargetHitTime - GameManager.Instance.Music.SongTimeInMilliseconds();

        if (timeRemaining <= -MsTilDestruction) Destroy(gameObject);

        float progress = 1f - (timeRemaining / PreBeatsVisualTime);

        return Mathf.Clamp01(progress);
    }

    void Update()
    {
        float currentProgress = GetProgress();

        Color currentColor = _image.color;

        if (currentProgress <= fadeDurationProgress)
        {
            float fadeProgress = currentProgress / fadeDurationProgress;
            currentColor.a = Mathf.Lerp(0f, maxOpacity, fadeProgress);
        }
        else
        {
            currentColor.a = maxOpacity;
        }

        _image.color = currentColor;

        float currentScale = Mathf.Lerp(startingScale, targetScale, currentProgress);
        transform.localScale = new Vector3(currentScale, currentScale, 1f);
    }

    private void Cancel()
    {
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        GameManager.EndBattle -= Cancel;
        GameManager.ResetGameState -= Cancel;
    }
}
