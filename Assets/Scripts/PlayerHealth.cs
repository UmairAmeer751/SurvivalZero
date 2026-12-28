// Tracks the player's health, healing, hurt SFX, and death event.
// Used on the Player object in Level01.
using System;
using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    [SerializeField] private int maxHealth = 100;

    public int CurrentHealth { get; private set; }
    public int MaxHealth => maxHealth;

    public static Action OnPlayerDied;

    private bool isDead;

    // Sets starting health to maxHealth.
    private void Awake()
    {
        CurrentHealth = maxHealth;
    }

    // Reduces health, plays hurt SFX, and triggers death if health reaches 0.
    public void TakeDamage(int amount)
    {
        if (isDead || amount <= 0)
        {
            return;
        }

        CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayHurt();
        }

        if (CurrentHealth == 0)
        {
            isDead = true;
            PlayDeathAnimation();
            OnPlayerDied?.Invoke();
        }
    }

    // Disables player movement/input/attack scripts and plays the death animation.
    private void PlayDeathAnimation()
    {
        PlayerController controller = GetComponent<PlayerController>();
        if (controller != null)
        {
            controller.enabled = false;
        }

        PlayerAttack attack = GetComponent<PlayerAttack>();
        if (attack != null)
        {
            attack.enabled = false;
        }

        PlayerInput input = GetComponent<PlayerInput>();
        if (input != null)
        {
            input.enabled = false;
        }

        Animator animator = GetComponentInChildren<Animator>();
        if (animator != null)
        {
            if (animator.layerCount > 1)
            {
                animator.SetLayerWeight(1, 0f);
            }
            animator.SetFloat("forwardSpeed", 0f);
            animator.SetTrigger("die");
        }
    }

    // Restores health up to maxHealth when picking up a medkit heart.
    public void Heal(int amount)
    {
        if (isDead || amount <= 0)
        {
            return;
        }

        CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
    }
}
