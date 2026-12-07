using System.Collections;
using UnityEngine;

// Деталь ПК: фізичне тіло, реакція на зіткнення та підсвічування
[RequireComponent(typeof(Rigidbody))]
public class PcPart : MonoBehaviour
{
    public enum PartType { Ram, Gpu, Cpu, Psu }

    public PartType type;
    public string displayName = "Деталь";
    [TextArea] public string description;
    [Tooltip("Швидкість удару (м/с), вище якої удар вважається небезпечним для деталі")]
    public float fragileSpeed = 2.5f;

    Renderer[] renderers;
    Color[] baseColors;
    MaterialPropertyBlock block;
    Color? highlight;
    Coroutine flashRoutine;

    public Rigidbody Body { get; private set; }

    void Awake()
    {
        Body = GetComponent<Rigidbody>();
        renderers = GetComponentsInChildren<Renderer>();
        baseColors = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
        {
            var m = renderers[i].sharedMaterial;
            baseColors[i] = m && m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white;
        }
        block = new MaterialPropertyBlock();
    }

    void OnCollisionEnter(Collision collision)
    {
        float speed = collision.relativeVelocity.magnitude;
        if (speed < 0.6f) return; // легкі дотики не логуємо
        if (collision.collider is CharacterController) return; // тіло гравця у VR – не перешкода

        if (collision.collider.CompareTag("Floor"))
        {
            EventLog.Add($"{displayName} впала на підлогу (удар {speed:0.0} м/с)", EventLog.Bad);
            Flash(new Color(1f, 0.2f, 0.2f));
        }
        else if (speed > fragileSpeed)
        {
            EventLog.Add($"{displayName}: сильний удар об «{collision.collider.name}» ({speed:0.0} м/с)", EventLog.Warn);
            Flash(new Color(1f, 0.6f, 0.1f));
        }
    }

    // Постійне підсвічування (наприклад, деталь у зоні перевірки); null – вимкнути
    public void SetHighlight(Color? color)
    {
        highlight = color;
        if (flashRoutine == null) ApplyTint(highlight);
    }

    public void Flash(Color color)
    {
        if (!isActiveAndEnabled) return;
        if (flashRoutine != null) StopCoroutine(flashRoutine);
        flashRoutine = StartCoroutine(FlashRoutine(color));
    }

    IEnumerator FlashRoutine(Color color)
    {
        ApplyTint(color);
        yield return new WaitForSeconds(0.6f);
        flashRoutine = null;
        ApplyTint(highlight);
    }

    void ApplyTint(Color? tint)
    {
        for (int i = 0; i < renderers.Length; i++)
        {
            if (!renderers[i]) continue;
            if (tint == null)
            {
                renderers[i].SetPropertyBlock(null);
                continue;
            }
            block.SetColor("_BaseColor", Color.Lerp(baseColors[i], tint.Value, 0.55f));
            renderers[i].SetPropertyBlock(block);
        }
    }
}
