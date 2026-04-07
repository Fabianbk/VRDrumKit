using UnityEngine;
using UnityEngine.XR;

public class DrumStick : MonoBehaviour
{
    [Header("Settings")]
    public XRNode controllerNode = XRNode.LeftHand;
    public float velocityMultiplier = 1.5f;
    public float maxVelocity = 5f;
    
    [Header("Debug")]
    public Vector3 currentVelocity;
    public float currentSpeed;
    
    private Vector3 previousPosition;
    private Vector3 velocity;
    
    void Start()
    {
        previousPosition = transform.position;
    }
    
    void FixedUpdate()
    {
        // Calculate velocity based on position change
        Vector3 currentPosition = transform.position;
        velocity = (currentPosition - previousPosition) / Time.fixedDeltaTime;
        previousPosition = currentPosition;
        
        currentVelocity = velocity;
        currentSpeed = velocity.magnitude;
    }
    
    public float GetHitVelocity()
    {
        // Return velocity magnitude clamped to max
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
                drumPad.OnHit(hitVelocity);
            }
        }
    }
}