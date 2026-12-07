using UnityEngine;

// Підпис завжди повернутий до користувача (лише навколо вертикальної осі)
public class Billboard : MonoBehaviour
{
    void LateUpdate()
    {
        var cam = Camera.main;
        if (!cam) return;
        var dir = Vector3.ProjectOnPlane(transform.position - cam.transform.position, Vector3.up);
        if (dir.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(dir);
    }
}
