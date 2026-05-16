using UnityEngine;

public class CameraMovement : MonoBehaviour
{
    public Transform target;          // Player to follow
    public Vector3 offset = new Vector3(0f, 10f, -5f); // Camera offset
    public float smoothSpeed = 5f;    // Follow smoothness
    public bool lookAtTarget = true;  // Should camera look at player

    void LateUpdate() {
        if (target == null)
        return;

        // Desired position
        Vector3 desiredPosition = target.position + offset;

        // Smoothly move camera
        Vector3 smoothedPosition = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);

        transform.position = smoothedPosition;

        // Optional: Always look at player
        if (lookAtTarget)
        {
            transform.LookAt(target);
        }
    }
}
