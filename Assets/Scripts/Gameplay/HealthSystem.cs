using UnityEngine;

public class HealthSystem : MonoBehaviour
{
    public event System.Action OnLivesDepleted;
    [SerializeField] private int maxLives = 3;
    [SerializeField] private float damageCooldown = 1.5f;

    [SerializeField] private UIManager uiManager;

    private int currentLives;
    private float nextDamageTime;

    private void Start()
    {
        currentLives = maxLives;

        UpdateHealthUI();

        Debug.Log("Starting lives: " + currentLives);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Obstacle"))
        {
            TakeDamage();
        }
    }

    private void TakeDamage()
    {
        if (currentLives <= 0) return;

        if (Time.time < nextDamageTime) return;

        currentLives--;

        nextDamageTime = Time.time + damageCooldown;

        UpdateHealthUI();

        Debug.Log("Collision! Lives remaining: " + currentLives);

        if (currentLives <= 0)
        {
            Debug.Log("GAME OVER!");
            
            OnLivesDepleted?.Invoke();
        }
    }

    private void UpdateHealthUI()
    {
        if (uiManager != null)
        {
            uiManager.UpdateLives(currentLives, maxLives);
        }
    }
}