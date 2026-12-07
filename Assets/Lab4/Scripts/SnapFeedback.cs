using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

// Зворотний зв'язок про фіксацію деталі в монтажному пазу: клацання і зелений спалах навколо слота
[RequireComponent(typeof(PartSocket))]
public class SnapFeedback : MonoBehaviour
{
    public Renderer flash;            // напівпрозора оболонка навколо слота
    public float duration = 0.5f;

    PartSocket socket;
    AudioSource audioSource;
    static AudioClip click;

    void Awake()
    {
        socket = GetComponent<PartSocket>();
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.spatialBlend = 1f;
        audioSource.playOnAwake = false;
        click ??= MakeClick();
        if (flash) flash.enabled = false;
        socket.selectEntered.AddListener(OnSnap);
    }

    void OnSnap(SelectEnterEventArgs args)
    {
        audioSource.PlayOneShot(click, 0.8f);
        if (flash) { StopAllCoroutines(); StartCoroutine(Flash()); }
    }

    IEnumerator Flash()
    {
        flash.enabled = true;
        var t = flash.transform;
        Vector3 baseScale = t.localScale;
        for (float k = 0; k < 1f; k += Time.deltaTime / duration)
        {
            t.localScale = baseScale * (1f + 0.6f * k);
            yield return null;
        }
        t.localScale = baseScale;
        flash.enabled = false;
    }

    // Коротке «клацання» фіксатора: два затухаючі імпульси, згенеровані програмно
    static AudioClip MakeClick()
    {
        const int rate = 44100;
        var data = new float[rate / 10];
        for (int i = 0; i < data.Length; i++)
        {
            float t = i / (float)rate;
            float a = Mathf.Exp(-t * 180f) * Mathf.Sin(2 * Mathf.PI * 2200f * t);
            float b = t > 0.035f ? Mathf.Exp(-(t - 0.035f) * 220f) * Mathf.Sin(2 * Mathf.PI * 1600f * t) : 0f;
            data[i] = 0.6f * a + 0.4f * b;
        }
        var clip = AudioClip.Create("Click", data.Length, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
