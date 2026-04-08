using UnityEngine;
using UnityEngine.XR;
using System.Runtime.InteropServices;
using System.Collections;

/// <summary>
/// Enhanced DrumPad with haptic feedback and better DirectInput support
/// </summary>
public class DrumPad : MonoBehaviour
{
    [Header("DTXMania Mapping")]
    [Tooltip("Keyboard key to send to DTXMania")]
    public KeyCode drumKey = KeyCode.F;

    [Header("Hit Detection Settings")]
    [Tooltip("Minimum velocity to register a hit")]
    [Range(0.1f, 3.0f)]
    public float minimumVelocity = 0.5f;
    
    [Tooltip("Cooldown between hits (seconds)")]
    [Range(0.01f, 0.2f)]
    public float cooldownTime = 0.05f;

    [Header("Haptic Feedback")]
    [Tooltip("Enable controller vibration on hit")]
    public bool enableHaptics = true;
    
    [Tooltip("Haptic intensity multiplier (0-1)")]
    [Range(0f, 1f)]
    public float hapticIntensity = 0.7f;
    
    [Tooltip("Haptic duration (seconds)")]
    [Range(0.05f, 0.3f)]
    public float hapticDuration = 0.1f;

    [Header("Visual Feedback")]
    public Color hitColor = Color.yellow;
    
    [Range(0.05f, 0.5f)]
    public float flashDuration = 0.1f;
    
    [Tooltip("Particle effect on hit (optional)")]
    public ParticleSystem hitParticles;

    [Header("Audio Feedback")]
    public AudioClip hitSound;

    // Private components
    private Renderer padRenderer;
    private Color originalColor;
    private float lastHitTime = 0f;
    private AudioSource audioSource;
    private bool isFlashing = false;
    private DrumStick lastHitStick; // Track which stick hit us

    // Windows API for DirectInput compatibility
    [DllImport("user32.dll")]
    private static extern uint keybd_event(byte bVk, byte bScan, uint dwFlags, int dwExtraInfo);

    [DllImport("user32.dll")]
    private static extern uint MapVirtualKey(uint uCode, uint uMapType);

    private const uint KEYEVENTF_KEYDOWN = 0x0000;
    private const uint KEYEVENTF_KEYUP = 0x0002;
    private const uint KEYEVENTF_SCANCODE = 0x0008;

    void Start()
    {
        padRenderer = GetComponent<Renderer>();
        if (padRenderer != null)
        {
            originalColor = padRenderer.material.color;
        }

        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0.5f;
    }

    /// <summary>
    /// Called by DrumStick when collision occurs
    /// </summary>
    public void OnHit(float velocity, DrumStick drumStick = null)
    {
        // Cooldown check
        if (Time.time - lastHitTime < cooldownTime)
        {
            return;
        }

        // Velocity threshold check
        if (velocity < minimumVelocity)
        {
            return;
        }

        lastHitTime = Time.time;
        lastHitStick = drumStick;

        // Send input to DTXMania
        SendKeyPress(drumKey);

        // Haptic feedback
        if (enableHaptics && drumStick != null)
        {
            TriggerHaptic(drumStick, velocity);
        }

        // Visual feedback
        if (padRenderer != null)
        {
            StartCoroutine(FlashPad());
        }

        // Particle effect
        if (hitParticles != null)
        {
            hitParticles.Play();
        }

        // Audio feedback
        if (hitSound != null && audioSource != null)
        {
            float volume = Mathf.Clamp01(velocity / 5f);
            audioSource.PlayOneShot(hitSound, volume);
        }

        Debug.Log($"{gameObject.name} HIT! Velocity: {velocity:F2}, Key: {drumKey}");
    }

    /// <summary>
    /// Trigger haptic feedback on the controller that hit the pad
    /// </summary>
    void TriggerHaptic(DrumStick drumStick, float velocity)
    {
        if (drumStick == null) return;

        // Get the controller device
        InputDevice device = InputDevices.GetDeviceAtXRNode(drumStick.controllerNode);

        if (device.isValid)
        {
            HapticCapabilities capabilities;
            if (device.TryGetHapticCapabilities(out capabilities))
            {
                if (capabilities.supportsImpulse)
                {
                    // Scale intensity based on hit velocity
                    float intensity = Mathf.Clamp01((velocity / 5f) * hapticIntensity);
                    device.SendHapticImpulse(0, intensity, hapticDuration);
                }
            }
        }
    }

    /// <summary>
    /// Convert Unity KeyCode to Windows Virtual Key Code
    /// </summary>
    byte GetWindowsVK(KeyCode key)
    {
        switch (key)
        {
            // Letters
            case KeyCode.A: return 0x41;
            case KeyCode.B: return 0x42;
            case KeyCode.C: return 0x43;
            case KeyCode.D: return 0x44;
            case KeyCode.E: return 0x45;
            case KeyCode.F: return 0x46;
            case KeyCode.G: return 0x47;
            case KeyCode.H: return 0x48;
            case KeyCode.I: return 0x49;
            case KeyCode.J: return 0x4A;
            case KeyCode.K: return 0x4B;
            case KeyCode.L: return 0x4C;
            case KeyCode.S: return 0x53;
            
            // Common keys
            case KeyCode.Space: return 0x20;
            case KeyCode.Return: return 0x0D;
            
            default: return (byte)key;
        }
    }

    /// <summary>
    /// Send keyboard input with DirectInput compatibility
    /// </summary>
    void SendKeyPress(KeyCode key)
    {
        byte vkCode = GetWindowsVK(key);
        byte scanCode = (byte)MapVirtualKey(vkCode, 0);

        // Key down with scan code (DirectInput compatible)
        keybd_event(vkCode, scanCode, KEYEVENTF_KEYDOWN | KEYEVENTF_SCANCODE, 0);
        
        // Key up after delay
        StartCoroutine(SendKeyUpRoutine(vkCode, scanCode));
    }

    /// <summary>
    /// Release key after short delay
    /// </summary>
    IEnumerator SendKeyUpRoutine(byte vkCode, byte scanCode)
    {
        yield return new WaitForSeconds(0.05f);
        keybd_event(vkCode, scanCode, KEYEVENTF_KEYUP | KEYEVENTF_SCANCODE, 0);
    }

    /// <summary>
    /// Visual feedback - flash pad color
    /// </summary>
    IEnumerator FlashPad()
    {
        if (isFlashing) yield break;

        isFlashing = true;
        padRenderer.material.color = hitColor;
        yield return new WaitForSeconds(flashDuration);
        padRenderer.material.color = originalColor;
        isFlashing = false;
    }
}
