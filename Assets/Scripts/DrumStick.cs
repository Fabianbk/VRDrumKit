using UnityEngine;
using UnityEngine.XR;

/// <summary>
/// Enhanced DrumStick with better velocity detection and haptic support
/// </summary>
public class DrumStick : MonoBehaviour
{
    [Header("Settings")]
    [Tooltip("Which VR controller this drumstick is attached to")]
    public XRNode controllerNode = XRNode.LeftHand;
    
    [Tooltip("Velocity calculation multiplier")]
    [Range(0.5f, 3.0f)]
    public float velocityMultiplier = 1.5f;
    
    [Tooltip("Maximum velocity cap")]
    [Range(3f, 10f)]
    public float maxVelocity = 5f;
    
    [Header("Visual Feedback")]
    [Tooltip("Trail renderer for drumstick motion (optional)")]
    public TrailRenderer stickTrail;
    
    [Header("Debug Info")]
    public Vector3 currentVelocity;
    public float currentSpeed;
    
    // Private variables
    private Vector3 previousPosition;
    private Vector3 velocity;
    
    void Start()
    {
        previousPosition = transform.position;
        
        // Optional: Auto-create trail renderer
        if (stickTrail == null && GetComponent<TrailRenderer>() != null)
        {
            stickTrail = GetComponent<TrailRenderer>();
        }
    }
    
    void FixedUpdate()
    {
        // Calculate velocity
        Vector3 currentPosition = transform.position;
        velocity = (currentPosition - previousPosition) / Time.fixedDeltaTime;
        previousPosition = currentPosition;
        
        // Update debug info
        currentVelocity = velocity;
        currentSpeed = velocity.magnitude;
        
        // Optional: Make trail brighter based on speed
        if (stickTrail != null)
        {
            Color trailColor = stickTrail.startColor;
            trailColor.a = Mathf.Clamp01(currentSpeed / 3f);
            stickTrail.startColor = trailColor;
        }
    }
    
    /// <summary>
    /// Get current hit velocity
    /// </summary>
    public float GetHitVelocity()
    {
        float speed = velocity.magnitude * velocityMultiplier;
        return Mathf.Clamp(speed, 0f, maxVelocity);
    }
    
    void OnTriggerEnter(Collider other)
    {
        // Check if we hit a drum pad
        if (other.CompareTag("DrumPad"))
        {
            DrumPad drumPad = other.GetComponent<DrumPad>();
            if (drumPad != null)
            {
                float hitVelocity = GetHitVelocity();
                // Pass 'this' drumstick to the pad for haptic feedback
                drumPad.OnHit(hitVelocity, this);
            }
        }
    }
}
