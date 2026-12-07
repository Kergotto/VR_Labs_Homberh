using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.XR.Hands;

// Обробка позицій пальців: читає суглоби обох рук з XRHandSubsystem, визначає жест
// (щипок, вказівний палець, кулак, відкрита долоня) і показує стан на панелі
public class HandTrackingMonitor : MonoBehaviour
{
    public enum Gesture { None, Open, Point, Pinch, Fist, Other }

    public TMP_Text text;
    public float pinchOn = 0.02f;     // відстань великий–вказівний для щипка, м

    public static Gesture LeftGesture { get; private set; }
    public static Gesture RightGesture { get; private set; }

    XRHandSubsystem subsystem;
    readonly Gesture[] last = new Gesture[2];
    float nextText;

    void Update()
    {
        if (subsystem == null || !subsystem.running)
        {
            var list = new List<XRHandSubsystem>();
            SubsystemManager.GetSubsystems(list);
            subsystem = list.Find(s => s.running);
            if (subsystem == null) { Show("Підсистема відстеження рук не запущена"); return; }
        }

        var sb = new System.Text.StringBuilder("<b>Відстеження рук</b>\n<size=80%>");
        Describe(subsystem.leftHand, 0, "Ліва", sb);
        Describe(subsystem.rightHand, 1, "Права", sb);
        LeftGesture = last[0];
        RightGesture = last[1];
        if (Time.time >= nextText) { nextText = Time.time + 0.1f; Show(sb.ToString()); }
    }

    void Describe(XRHand hand, int i, string name, System.Text.StringBuilder sb)
    {
        if (!hand.isTracked)
        {
            sb.Append($"{name}: <color=#FF8080>не відстежується</color>\n\n\n");
            Changed(i, name, Gesture.None);
            return;
        }
        Pose Joint(XRHandJointID id) => hand.GetJoint(id).TryGetPose(out var p) ? p : Pose.identity;
        Vector3 thumb = Joint(XRHandJointID.ThumbTip).position, index = Joint(XRHandJointID.IndexTip).position;
        float pinch = Vector3.Distance(thumb, index);

        bool indexExt = Extended(hand, XRHandJointID.IndexProximal, XRHandJointID.IndexIntermediate, XRHandJointID.IndexDistal, XRHandJointID.IndexTip);
        bool middleExt = Extended(hand, XRHandJointID.MiddleProximal, XRHandJointID.MiddleIntermediate, XRHandJointID.MiddleDistal, XRHandJointID.MiddleTip);
        bool ringExt = Extended(hand, XRHandJointID.RingProximal, XRHandJointID.RingIntermediate, XRHandJointID.RingDistal, XRHandJointID.RingTip);
        bool littleExt = Extended(hand, XRHandJointID.LittleProximal, XRHandJointID.LittleIntermediate, XRHandJointID.LittleDistal, XRHandJointID.LittleTip);
        int ext = (indexExt ? 1 : 0) + (middleExt ? 1 : 0) + (ringExt ? 1 : 0) + (littleExt ? 1 : 0);

        Gesture g = pinch < pinchOn ? Gesture.Pinch
            : indexExt && ext == 1 ? Gesture.Point
            : ext == 0 ? Gesture.Fist
            : ext == 4 ? Gesture.Open
            : Gesture.Other;
        Changed(i, name, g);

        sb.Append($"{name}: <color=#80FF99>{Name(g)}</color>\n");
        sb.Append($"  пальці В{Mark(indexExt)} С{Mark(middleExt)} Б{Mark(ringExt)} М{Mark(littleExt)}, щипок {pinch * 100f:0.0} см\n");
        sb.Append($"  кінчик вказівного ({index.x:0.00}; {index.y:0.00}; {index.z:0.00})\n");
    }

    // Палець випрямлений, якщо фаланги майже на одній прямій
    static bool Extended(XRHand hand, XRHandJointID a, XRHandJointID b, XRHandJointID c, XRHandJointID d)
    {
        if (!hand.GetJoint(a).TryGetPose(out var pa) || !hand.GetJoint(b).TryGetPose(out var pb) ||
            !hand.GetJoint(c).TryGetPose(out var pc) || !hand.GetJoint(d).TryGetPose(out var pd)) return false;
        Vector3 first = (pb.position - pa.position).normalized, lastSeg = (pd.position - pc.position).normalized;
        return Vector3.Dot(first, lastSeg) > 0.8f;
    }

    // жест зберігається для інших скриптів (LeftGesture/RightGesture) і показується на панелі
    void Changed(int i, string name, Gesture g) => last[i] = g;

    static string Mark(bool on) => on ? "+" : "-";   // + випрямлений, - зігнутий

    public static string Name(Gesture g) => g switch
    {
        Gesture.Open => "відкрита долоня",
        Gesture.Point => "вказівний палець",
        Gesture.Pinch => "щипок",
        Gesture.Fist => "кулак (обхват)",
        Gesture.Other => "проміжне положення",
        _ => "немає",
    };

    void Show(string s) { if (text) text.text = s; }
}
