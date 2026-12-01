using HealthSystem;
using System;
using UnityEngine;

public class Character : MonoBehaviour
{
    public event Action Died;
    public int CurrentHealth => health != null ? health.GetCurrentHealth() : 0;
    [SerializeField] private Transform interactionPoint;
    [SerializeField] private float interactionRadius;
    [SerializeField] private LayerMask interactionLayer;
    private Collider[] interactables = new Collider[5];

    [Header("Health Settings")]
    public IHealth health;
    [SerializeField, Min(1)] private int initialHealth = 100;
    [SerializeField, Tooltip("Demo-only: let the scene game-over controller handle death without deactivating this player.")]
    private bool useExternalDeathFlow;

    [Header("Wwise Hit Feedback")]
    [SerializeField] private bool playHitSwitchEvent = true;

    [Header("Damage Settings")]
    [SerializeField, Min(0f)] private float damageCooldown = 0.5f;

    private const uint HitSwitchGroupId = 1116398592;
    private const uint OneHitSwitchId = 1850445558;
    private const uint TwoHitSwitchId = 3681276200;
    private const uint ThreeHitSwitchId = 1511018886;

    // Metrics tracking
    private MetricsManager _metricsManager;
    private string _lastDeathCause = "unknown";
    private int _consecutiveHitCount;
    private DestructiblePlatformService _platformService;
    private float _nextDamageTime;
    private LowHealthScreenEffect _healthScreenEffect;
    private bool _isDead;

    private void Awake()
    {
        ServiceLocator.Instance.SetService(nameof(Character), this);
    }

    void Start()
    {
        health = new Health(initialHealth);
        health.OnDeath += Die;
        _healthScreenEffect = FindObjectOfType<LowHealthScreenEffect>();
        BindHealthScreenEffect();
        
        _platformService = ServiceLocator.Instance.GetService(nameof(DestructiblePlatformService)) as DestructiblePlatformService;
        if (_platformService != null)
        {
            health.OnDeath += _platformService.ReactivateAllPlatforms;
        }

        _metricsManager = MetricsManager.Instance;
    }

    void Update()
    {
        if (!_isDead && Input.GetKeyDown(KeyCode.E))
        {
            TryInteract();
        }
    }

    private void TryInteract()
    {
        Debug.Log("Tried interacting");

        int elements = Physics.OverlapSphereNonAlloc(interactionPoint.position, interactionRadius,
            interactables, interactionLayer);
        if (elements == 0)
        {
            Debug.Log("No interactables found");
            return;
        }

        for (int i = 0; i < elements; i++)
        {
            var interactable = interactables[i];

            var interactableComponent = interactable.GetComponent<IInteractable>();
            if (interactableComponent == null)
                interactableComponent = interactable.GetComponentInParent<IInteractable>();

            if (interactableComponent != null)
            {
                interactableComponent.Interact();
                return;
            }
        }
    }

    public void SetHP(int value)
    {
        if (health != null)
        {
            health.OnDeath -= Die;
            if (_platformService != null)
                health.OnDeath -= _platformService.ReactivateAllPlatforms;
        }

        initialHealth = Mathf.Max(1, value);
        health = new Health(initialHealth);
        _isDead = false;
        health.OnDeath += Die;
        if (_platformService != null)
            health.OnDeath += _platformService.ReactivateAllPlatforms;
        BindHealthScreenEffect();
        _consecutiveHitCount = 0;
    }

    private void BindHealthScreenEffect()
    {
        if (_healthScreenEffect != null)
            _healthScreenEffect.Bind(health);
    }

    /// <summary>Applies damage and selects the Wwise hit switch in hit order.</summary>
    public void TakeDamage(int damage, string deathCause = null)
    {
        if (_isDead || health == null || damage <= 0 || health.GetCurrentHealth() <= 0)
            return;

        if (Time.time < _nextDamageTime)
            return;

        _nextDamageTime = Time.time + damageCooldown;

        if (!string.IsNullOrEmpty(deathCause))
            SetDeathCause(deathCause);

        health.TakeDamage(damage);
        _consecutiveHitCount++;
        PostHitSound();
    }

    public void Heal(int amount)
    {
        if (health == null || amount <= 0)
            return;

        health.Heal(amount);

        // A full recovery starts a fresh sequence of hit reactions.
        if (health.GetCurrentHealth() >= health.GetMaxHealth())
            _consecutiveHitCount = 0;
    }

    private void OnValidate()
    {
        initialHealth = 100;
    }

    private void PostHitSound()
    {
        if (!playHitSwitchEvent)
            return;

        if (!AkSoundEngine.IsInitialized())
        {
            Debug.LogWarning("Wwise is not initialized; hit sound was skipped.", this);
            return;
        }

        uint switchId = _consecutiveHitCount switch
        {
            1 => OneHitSwitchId,
            2 => TwoHitSwitchId,
            _ => ThreeHitSwitchId
        };

        AkSoundEngine.SetSwitch(HitSwitchGroupId, switchId, gameObject);
        AkSoundEngine.PostEvent("Play_SWC_Hit", gameObject);
    }

    public void SetShield(int shieldAmount)
    {
        if (health is ShieldDecorator shieldDecorator)
        {
            shieldDecorator.SetShield(shieldAmount);
        }
        else
        {
            health = new ShieldDecorator(health, shieldAmount);
        }

        Debug.Log($"Shield set to {shieldAmount}");
    }

    /// <summary>
    /// Registrar la causa de muerte antes de morir
    /// </summary>
    public void SetDeathCause(string cause)
    {
        _lastDeathCause = cause;
    }

    private void Die()
    {
        if (_isDead)
            return;

        _isDead = true;
        Debug.Log("Character has died.");

        // METRICS: Enviar evento de muerte
        if (_metricsManager != null)
        {
            _metricsManager.OnPlayerDied(_lastDeathCause, transform.position);
        }

        Died?.Invoke();

        if (useExternalDeathFlow)
        {
            _lastDeathCause = "unknown";
            return;
        }

        gameObject.SetActive(false);

        var lifeService = ServiceLocator.Instance.GetService(nameof(LifeService)) as LifeService;

        if (lifeService != null)
        {
            lifeService.ReduceLife();

            if (lifeService.GetCurrentLives() > 0)
            {
                var platformService = ServiceLocator.Instance.GetService(nameof(DestructiblePlatformService)) as DestructiblePlatformService;
                if (platformService != null)
                {
                    Debug.Log("Reactivating platforms...");
                    platformService.ReactivateAllPlatforms();
                }
                
                var checkpointManager = ServiceLocator.Instance.GetService(nameof(CheckpointManager)) as CheckpointManager;
                if (checkpointManager != null)
                {
                    checkpointManager.Respawn(gameObject);
                }
                else
                {
                    Debug.LogError("CheckpointManager not found in the ServiceLocator.");
                }
            }
            else
            {
                Debug.Log("Game Over: Permadeath triggered.");
                lifeService.OnPermadeath += HandlePermadeath;
            }
        }
        else
        {
            Debug.LogError("LifeService not found in the scene.");
        }

        // Resetear causa de muerte
        _lastDeathCause = "unknown";
    }

    private void HandlePermadeath()
    {
        Debug.Log("Game Over: Permadeath triggered.");
    }

    private void OnDrawGizmos()
    {
        if (interactionPoint == null)
            return;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(interactionPoint.position, interactionRadius);
    }
}
