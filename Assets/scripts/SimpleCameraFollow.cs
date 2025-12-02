using UnityEngine;

public class SimpleCameraFollow : MonoBehaviour
{
    public Transform target;

    [Header("Orbit Settings")]
    public float distance = 7f;
    public float minDistance = 4f;
    public float maxDistance = 12f;
    public float height = 3f;
    public float mouseSensitivityX = 3f;
    public float mouseSensitivityY = 2f;
    public float minPitch = -20f;
    public float maxPitch = 60f;

    [Header("Smoothing")]
    public float positionSmoothTime = 0.08f;

    private float yaw;
    private float pitch = 15f;
    private Vector3 positionVelocity;

    private void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (target != null)
            yaw = target.eulerAngles.y;
    }

    private void LateUpdate()
    {
        if (target == null) return;

        // Mouse look (A/D do NOT rotate camera)
        float mouseX = Input.GetAxis("Mouse X");
        float mouseY = Input.GetAxis("Mouse Y");

        yaw += mouseX * mouseSensitivityX;
        pitch -= mouseY * mouseSensitivityY;
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

        // Zoom
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (Mathf.Abs(scroll) > 0.001f)
        {
            distance -= scroll * 5f;
            distance = Mathf.Clamp(distance, minDistance, maxDistance);
        }

        // Build rotation from mouse movement
        Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);

        // Compute desired position
        Vector3 desiredPos = target.position + rot * new Vector3(0f, height, -distance);

        // Smooth movement toward desired position
        Vector3 smoothedPos = Vector3.SmoothDamp(
            transform.position,
            desiredPos,
            ref positionVelocity,
            positionSmoothTime
        );

        transform.position = smoothedPos;

        // Always look at the character
        transform.LookAt(target.position + Vector3.up * 1.5f);
    }
}
