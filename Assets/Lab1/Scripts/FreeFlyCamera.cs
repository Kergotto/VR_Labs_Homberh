using UnityEngine;
using UnityEngine.InputSystem;

// Тестова камера: WASD – рух, Q/E – вниз/вгору, ПКМ + миша – огляд, Shift – швидше
public class FreeFlyCamera : MonoBehaviour
{
    public float moveSpeed = 1.5f;
    public float fastMultiplier = 3f;
    public float lookSensitivity = 0.12f;
    [Tooltip("Камера не виходить за межі кімнати")]
    public Bounds allowedArea = new Bounds(new Vector3(0f, 1.5f, 0f), new Vector3(7.4f, 2.6f, 5.4f));

    float yaw, pitch;

    void Start()
    {
        Vector3 e = transform.eulerAngles;
        yaw = e.y;
        pitch = e.x > 180f ? e.x - 360f : e.x;
    }

    void Update()
    {
        var kb = Keyboard.current;
        var mouse = Mouse.current;
        if (kb == null) return;

        if (mouse != null && mouse.rightButton.isPressed)
        {
            Vector2 delta = mouse.delta.ReadValue() * lookSensitivity;
            yaw += delta.x;
            pitch = Mathf.Clamp(pitch - delta.y, -85f, 85f);
            transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
        }

        // рух у горизонтальній площині відносно напрямку погляду
        Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        Vector3 right = Vector3.ProjectOnPlane(transform.right, Vector3.up).normalized;
        Vector3 dir = Vector3.zero;
        if (kb.wKey.isPressed) dir += forward;
        if (kb.sKey.isPressed) dir -= forward;
        if (kb.dKey.isPressed) dir += right;
        if (kb.aKey.isPressed) dir -= right;
        if (kb.eKey.isPressed) dir += Vector3.up;
        if (kb.qKey.isPressed) dir -= Vector3.up;

        float speed = moveSpeed * (kb.leftShiftKey.isPressed ? fastMultiplier : 1f);
        Vector3 next = transform.position + dir.normalized * speed * Time.deltaTime;
        transform.position = allowedArea.ClosestPoint(next);
    }
}
