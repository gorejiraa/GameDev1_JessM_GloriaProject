using System;
using UnityEngine;

public class CounterAttack : MonoBehaviour
{
    public static event Action<float> OnChargeChanged;
    public static event Action OnChargeFull;
    public static event Action<int> OnCounterDamage;

    private AudioSource _audioSource;
    [SerializeField] private AudioClip _counterBarFilledSound;
    [SerializeField] private AudioClip _initiateCounterAttackSound;

    [SerializeField] private float _chargePerDodge = 5f;
    [SerializeField] private float _perfectBonus = 1.5f;
    [SerializeField] private float _maxCharge = 100f;
    [SerializeField] private int _damagePerHit = 2;
    [SerializeField] private int _perfectDamage = 3;
    private float _charge;
    private bool _enabled;
    public bool IsFull => _charge >= _maxCharge;
    public float ChargePercent => _charge / _maxCharge;

    void Start()
    {
        _audioSource = GetComponent<AudioSource>();

        Judge.OnDodgeSuccess += j => Add(_chargePerDodge + (j == Judgement.Perfect ? _perfectBonus : 0f));
        Judge.OnCounterStarted += () => 
        { 
            _charge = 0f; 
            OnChargeChanged?.Invoke(0f);
            if (_initiateCounterAttackSound != null) _audioSource.PlayOneShot(_initiateCounterAttackSound);
        };
        Judge.OnCounterHit += j => OnCounterDamage?.Invoke(j == Judgement.Perfect ? _perfectDamage : _damagePerHit);
        GameManager.ResetGameState += () => { _charge = 0f; OnChargeChanged?.Invoke(0f); };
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

    public void ResetValues() 
    {
        _enabled = true;
        _charge = 0;
        OnChargeChanged?.Invoke(_charge / _maxCharge);
    }
}
