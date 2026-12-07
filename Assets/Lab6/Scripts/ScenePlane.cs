using System;
using UnityEngine;

// Одна площина/об'єм із Meta Scene API у світових координатах.
// Площина лежить у локальній XY, нормаль – локальна +Z (для підлоги і столу вона дивиться вгору).
public class ScenePlane : MonoBehaviour
{
    public OVRSemanticLabels.Classification label;
    public Guid uuid;
    public bool hasRect;
    public Rect rect;
    public bool hasVolume;
    public Bounds volume;

    public Vector3 Normal => transform.forward;
    public Vector3 Center => transform.TransformPoint(hasRect ? (Vector3)rect.center : Vector3.zero);
    public float Area => hasRect ? rect.width * rect.height : 0f;
    public bool IsHorizontalUp => Vector3.Dot(Normal, Vector3.up) > 0.9f;

    // Проєкція точки на площину; true, якщо вона всередині прямокутника з відступом margin від країв
    public bool Project(Vector3 world, float margin, out Vector3 onPlane)
    {
        var local = transform.InverseTransformPoint(world);
        local.z = 0f;
        onPlane = transform.TransformPoint(local);
        if (!hasRect) return false;
        return local.x >= rect.xMin + margin && local.x <= rect.xMax - margin &&
               local.y >= rect.yMin + margin && local.y <= rect.yMax - margin;
    }

    // Найближча до world точка прямокутника (з відступом margin)
    public Vector3 Clamp(Vector3 world, float margin)
    {
        var local = transform.InverseTransformPoint(world);
        float mx = Mathf.Min(margin, rect.width / 2f), my = Mathf.Min(margin, rect.height / 2f);
        local.x = Mathf.Clamp(local.x, rect.xMin + mx, rect.xMax - mx);
        local.y = Mathf.Clamp(local.y, rect.yMin + my, rect.yMax - my);
        local.z = 0f;
        return transform.TransformPoint(local);
    }

    public static string Name(OVRSemanticLabels.Classification c) => c switch
    {
        OVRSemanticLabels.Classification.Floor => "Підлога",
        OVRSemanticLabels.Classification.Ceiling => "Стеля",
        OVRSemanticLabels.Classification.WallFace => "Стіна",
        OVRSemanticLabels.Classification.InvisibleWallFace => "Стіна",
        OVRSemanticLabels.Classification.InnerWallFace => "Стіна",
        OVRSemanticLabels.Classification.Table => "Стіл",
        OVRSemanticLabels.Classification.Couch => "Диван",
        OVRSemanticLabels.Classification.DoorFrame => "Двері",
        OVRSemanticLabels.Classification.WindowFrame => "Вікно",
        OVRSemanticLabels.Classification.Storage => "Шафа",
        OVRSemanticLabels.Classification.Bed => "Ліжко",
        OVRSemanticLabels.Classification.Screen => "Екран",
        OVRSemanticLabels.Classification.Lamp => "Лампа",
        OVRSemanticLabels.Classification.Plant => "Рослина",
        OVRSemanticLabels.Classification.WallArt => "Картина",
        _ => "Інше",
    };
}
