using UnityEngine;
using System.Runtime.InteropServices;
using System.Collections;

public class DrumPad : MonoBehaviour
{
    [Header("DTXMania Mapping")]
    public KeyCode drumKey = KeyCode.F;

    [Header("Settings")]
    public float minimumVelocity = 0.5f;
    public float cooldownTime = 0.05f;

    [Header("Visual Feedback")]
    public Color hitColor = Color.yellow;
    public float flashDuration = 0.1f;

    [Header("Audio Feedback")]
    public AudioClip hitSound;

    private Renderer padRenderer;
    private Color originalColor;
    private float lastHitTime = 0f;
    private AudioSource audioSource;
    private bool isFlashing = false;

    // Windows API
    [DllImport("user32.dll")]
    private static extern uint keybd_event(byte bVk, byte bScan, uint dwFlags, int dwExtraInfo);

    [DllImport("user32.dll")]
    private static extern uint MapVirtualKey(uint uCode, uint uMapType);

    private const uint KEYEVENTF_KEYDOWN = 0x0000;
    private const uint KEYEVENTF_KEYUP = 0x0002;
    private const uint KEYEVENTF_SCANCODE = 0x0008; // Flag สำคัญสำหรับหลอก DirectInput!

    void Start()
    {
        padRenderer = GetComponent<Renderer>();
        originalColor = padRenderer.material.color;

        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0.5f;
    }

    public void OnHit(float velocity)
    {
        if (Time.time - lastHitTime < cooldownTime) return;
        if (velocity < minimumVelocity) return;

        lastHitTime = Time.time;

        SendKeyPress(drumKey);

        StartCoroutine(FlashPad());

        if (hitSound != null)
        {
            audioSource.PlayOneShot(hitSound, velocity / 5f);
        }

        Debug.Log($"{gameObject.name} hit with velocity: {velocity:F2}");
    }

    byte GetWindowsVK(KeyCode key)
    {
        switch (key)
        {
            case KeyCode.F: return 0x46;
            case KeyCode.D: return 0x44;
            case KeyCode.J: return 0x4A;
            case KeyCode.K: return 0x4B;
            case KeyCode.Space: return 0x20;
            default: return (byte)key;
        }
    }

    void SendKeyPress(KeyCode key)
    {
        byte vkCode = GetWindowsVK(key);
        // แปลง Virtual Key เป็น Hardware Scan Code
        byte scanCode = (byte)MapVirtualKey(vkCode, 0);

        // ส่งคำสั่งโดยแนบ ScanCode และระบุ Flag ว่านี่คือ Hardware input
        keybd_event(vkCode, scanCode, KEYEVENTF_KEYDOWN | KEYEVENTF_SCANCODE, 0);
        
        // ใช้ Coroutine ส่ง KeyUp เพื่อให้สามารถส่ง Parameter (scanCode) ไปได้ด้วย
        StartCoroutine(SendKeyUpRoutine(vkCode, scanCode));
    }

    IEnumerator SendKeyUpRoutine(byte vkCode, byte scanCode)
    {
        yield return new WaitForSeconds(0.05f);
        keybd_event(vkCode, scanCode, KEYEVENTF_KEYUP | KEYEVENTF_SCANCODE, 0);
    }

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