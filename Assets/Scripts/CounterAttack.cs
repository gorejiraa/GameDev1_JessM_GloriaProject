using System;
using System.Collections;
using UnityEngine;

public class CounterAttack : MonoBehaviour
{
    public static event Action<float> OnChargeChanged;
    public static event Action OnChargeFull;
    public static event Action<int> OnCounterDamage;

    private Coroutine _attackEffectCoroutine;

    private AudioSource _audioSource;
    [Header("Audio")]
    [SerializeField] private AudioClip _counterBarFilledSound;
    [SerializeField] private AudioClip _initiateCounterAttackSound;

    [Header("Charge and Damage Values")]
    [SerializeField] private float _chargePerDodge = 5f;
    [SerializeField] private float _perfectBonus = 1.5f;
    [SerializeField] private float _maxCharge = 100f;
    [SerializeField] private int _damagePerHit = 2;
    [SerializeField] private int _perfectDamage = 3;

    [Header("Attack Effect Visual")]
    [SerializeField] private SpriteRenderer _attackEffectSprite;
    [SerializeField] private Sprite _horizontalAttackSprite;
    [SerializeField] private Sprite _verticalAttackSprite;
    [SerializeField] private float _flashInDuration = 0.05f;
    [SerializeField] private float _flashHoldDuration = 0.05f;
    [SerializeField] private float _flashFadeOutDuration = 0.05f;

    private float _charge;
    private bool _enabled;
    public bool IsFull => _charge >= _maxCharge;
    public float ChargePercent => _charge / _maxCharge;

    void Start()
    {
        _audioSource = GetComponent<AudioSource>();

        SetAttackEffectAlpha(0);

        Judge.OnDodgeSuccess += j => Add(_chargePerDodge + (j == Judgement.Perfect ? _perfectBonus : 0f));
        Judge.OnCounterStarted += () => 
        { 
            _charge = 0f; 
            OnChargeChanged?.Invoke(0f);
            if (_initiateCounterAttackSound != null) _audioSource.PlayOneShot(_initiateCounterAttackSound);
        };
        Judge.OnCounterHit += j =>
        {
            OnCounterDamage?.Invoke(j == Judgement.Perfect ? _perfectDamage : _damagePerHit);
            FlashAttackEffect();
        };
        GameManager.ResetGameState += () => 
        {
            _charge = 0f; 
            OnChargeChanged?.Invoke(0f); 
        };
        PlayerController.OnPlayerAction += (note, t) => SetAttackEffectSprite((Note)note);
        _charge = 0f; 
        OnChargeChanged?.Invoke(0f);
    }

    private void Add(float amount)
    {
        if (!_enabled) return;

        bool wasFull = IsFull;
        _charge = Mathf.Min(_charge + amount, _maxCharge);
        OnChargeChanged?.Invoke(_charge / _maxCharge);
        if (!wasFull && IsFull)
        {
            if (_counterBarFilledSound != null) _audioSource.PlayOneShot(_counterBarFilledSound);
            OnChargeFull?.Invoke();
        }
    }

    public void ToggleEnabled(bool toggle)
    {
        _enabled = toggle;
    }

    public void Fill() 
    {
        Add(_maxCharge);
    }

    private void SetAttackEffectSprite(Note note) 
    {
        switch (note) 
        {
            case Note.Up:
                _attackEffectSprite.sprite = _verticalAttackSprite;
                _attackEffectSprite.flipY = true;
                _attackEffectSprite.flipX = false;
                break;
            case Note.Down:
                _attackEffectSprite.sprite = _verticalAttackSprite;
                _attackEffectSprite.flipY = false;
                _attackEffectSprite.flipX = false;
                break;
            case Note.Left:
                _attackEffectSprite.sprite = _horizontalAttackSprite;
                _attackEffectSprite.flipX = true;
                _attackEffectSprite.flipY = false;
                break;
            case Note.Right:
                _attackEffectSprite.sprite = _horizontalAttackSprite;
                _attackEffectSprite.flipX = false;
                _attackEffectSprite.flipY = false;
                break;
        }
    }

    private void FlashAttackEffect() 
    {
        if (_attackEffectCoroutine != null) StopCoroutine(_attackEffectCoroutine);

        _attackEffectCoroutine = StartCoroutine(FlashAttackRoutine());
    }

    private IEnumerator FlashAttackRoutine() 
    {
        yield return LerpAttackEffectAlpha(_attackEffectSprite.color.a, 1f, _flashInDuration);

        if (_flashHoldDuration > 0f) yield return new WaitForSeconds(_flashHoldDuration);

        yield return LerpAttackEffectAlpha(1f, 0f, _flashFadeOutDuration);
    }

    private IEnumerator LerpAttackEffectAlpha(float startAlpha, float targetAlpha, float duration)
    {
        if (duration <= 0f)
        {
            SetAttackEffectAlpha(targetAlpha);
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            SetAttackEffectAlpha(Mathf.Lerp(startAlpha, targetAlpha, elapsed / duration));
            yield return null;
        }

        SetAttackEffectAlpha(targetAlpha);
    }

    private void SetAttackEffectAlpha(float alpha)
    {
        Color color = _attackEffectSprite.color;
        color.a = alpha;
        _attackEffectSprite.color = color;
    }

    public void ResetValues() 
    {
        SetAttackEffectAlpha(0);
        _enabled = true;
        _charge = 0;
        OnChargeChanged?.Invoke(_charge / _maxCharge);
    }
}
