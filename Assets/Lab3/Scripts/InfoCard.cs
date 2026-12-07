using TMPro;
using UnityEngine;

// Спливаюча картка у світовому просторі: висить над об'єктом, повернута до користувача, плавно з'являється
[RequireComponent(typeof(CanvasGroup))]
public class InfoCard : MonoBehaviour
{
    public static InfoCard Instance { get; private set; }

    public TMP_Text title;
    public TMP_Text body;
    public Transform head;
    public float gap = 0.06f;         // м над верхом об'єкта
    public float pull = 0.15f;        // м у бік користувача – щоб картку не закривав корпус
    public float fadeSpeed = 6f;
    public float hideDelay = 0.35f;   // щоб картка не блимала між деталями

    CanvasGroup group;
    InfoSource current;
    float hideAt = -1f;

    void Awake()
    {
        Instance = this;
        group = GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
    }

    public void Show(InfoSource src)
    {
        if (current != src)
        {
            current = src;
            title.text = src.title;
            body.text = src.Body;
        }
        hideAt = -1f;
    }

    public void Hide(InfoSource src)
    {
        if (current == src) hideAt = Time.time + hideDelay;
    }

    public void Refresh(InfoSource src)
    {
        if (current == src) body.text = src.Body;
    }

    void LateUpdate()
    {
        if (hideAt > 0f && Time.time >= hideAt)
        {
            current = null;
            hideAt = -1f;
        }
        float target = current ? 1f : 0f;
        group.alpha = Mathf.MoveTowards(group.alpha, target, fadeSpeed * Time.deltaTime);
        if (!current) return;

        var b = current.Bounds();
        var pos = new Vector3(b.center.x, b.max.y + gap, b.center.z);
        // картка завжди обернена до камери (по горизонталі)
        var dir = Vector3.ProjectOnPlane(pos - head.position, Vector3.up);
        if (dir.sqrMagnitude > 1e-4f)
        {
            transform.rotation = Quaternion.LookRotation(dir);
            pos -= dir.normalized * Mathf.Min(pull, dir.magnitude * 0.5f);
        }
        transform.position = pos;
    }
}
