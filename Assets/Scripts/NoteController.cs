using UnityEngine;

public class NoteController : MonoBehaviour
{
    public float TargetHitTime { get; private set; }
    [SerializeField] private SpriteRenderer spriteRenderer;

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

    [Header("Counterattack Positioning")]
    [SerializeField] private float offsetMax = 10f;

    private void Start()
    {
        GameManager.EndBattle += Cancel;
        PlayerStatus.OnPlayerHealthEmpty += Cancel;
        EnemyEncounter.OnEnemyHealthEmpty += Cancel;
        Judge.OnCounterStarted += Cancel;
    }

    public void Initialize(float hitTime, Note note, bool gold = false)
    {
        TargetHitTime = hitTime;
        transform.position = GameManager.Instance.IndicatorManager.GetIndicatorPosition(note);
        targetScale = GameManager.Instance.IndicatorManager.GetIndicatorScale(note).x;
        startingScale = targetScale * startingScaleRatio;
        Color color = spriteRenderer.color;
        if (gold) color = Color.gold;
        color.a = 0f;
        spriteRenderer.color = color;
    }

    public float GetProgress()
    {
        float timeRemaining = TargetHitTime - GameManager.Instance.Music.SongTimeInMilliseconds();

        if (timeRemaining <= -MsTilDestruction) Destroy(gameObject);

        float progress = 1f - (timeRemaining / PreBeatsVisualTime);

        return Mathf.Clamp01(progress);
    }

    private void HoverEnemy() 
    {
        Vector3 enemyPos = GameManager.Instance.Enemy.transform.position;

        Vector3 randomOffset = new Vector3(Random.Range(-offsetMax, offsetMax), Random.Range(0, offsetMax));

        transform.position = enemyPos + randomOffset;
        targetScale = 0;
    }

    void Update()
    {
        float currentProgress = GetProgress();

        Color currentColor = spriteRenderer.color;

        if (currentProgress <= fadeDurationProgress)
        {
            float fadeProgress = currentProgress / fadeDurationProgress;
            currentColor.a = Mathf.Lerp(0f, maxOpacity, fadeProgress);
        }
        else
        {
            currentColor.a = maxOpacity;
        }

        spriteRenderer.color = currentColor;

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
        PlayerStatus.OnPlayerHealthEmpty -= Cancel;
        EnemyEncounter.OnEnemyHealthEmpty -= Cancel;
        Judge.OnCounterStarted -= Cancel;
    }
}
