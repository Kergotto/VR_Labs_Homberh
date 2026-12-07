using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// Пріоритет дотику: коли кінчик контролера біля екрана планшета, промінь цієї руки не взаємодіє з UI
// (інакше наведений на планшет промінь блокує poke у групі взаємодії руки)
public class PokePriority : MonoBehaviour
{
    public RectTransform screen;
    public float nearDistance = 0.06f;   // м перед екраном
    public float margin = 0.05f;         // м за краями екрана
    public float keyboardHeight = 340f;  // пікселі канви під екраном (віртуальна клавіатура)

    readonly List<(XRPokeInteractor poke, NearFarInteractor ray)> hands = new();

    void Start()
    {
        var rays = FindObjectsByType<NearFarInteractor>(FindObjectsSortMode.None);
        foreach (var poke in FindObjectsByType<XRPokeInteractor>(FindObjectsSortMode.None))
            foreach (var ray in rays)
                if (ray.handedness == poke.handedness)
                    hands.Add((poke, ray));
    }

    void Update()
    {
        foreach (var (poke, ray) in hands)
        {
            bool near = screen.gameObject.activeInHierarchy && IsNear(poke.GetAttachTransform(null).position);
            if (ray.enableUIInteraction != near) continue;
            ray.enableUIInteraction = !near;
            ray.enableFarCasting = !near;   // і не «простріл» крізь планшет до об'єктів позаду
        }
    }

    bool IsNear(Vector3 tip)
    {
        var local = screen.InverseTransformPoint(tip);
        float m = margin / screen.lossyScale.x;
        bool inside = local.x > screen.rect.xMin - m && local.x < screen.rect.xMax + m &&
                      local.y > screen.rect.yMin - keyboardHeight - m && local.y < screen.rect.yMax + m;
        float depth = Vector3.Dot(tip - screen.position, -screen.forward);   // > 0 – перед екраном
        return inside && depth < nearDistance && depth > -0.05f;
    }
}
