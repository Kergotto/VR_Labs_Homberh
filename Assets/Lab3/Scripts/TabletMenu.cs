using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Планшет у світовому просторі: відкривається кнопкою меню контролера перед користувачем, має вкладки
public class TabletMenu : MonoBehaviour
{
    public GameObject tablet;
    public Transform head;
    public GameObject[] pages;
    public Button[] tabs;
    public float distance = 1.0f;    // м перед очима – далі за контролери, щоб промінь охоплював увесь екран
    public float drop = 0.15f;       // м нижче рівня очей
    public float side = 0.1f;        // м праворуч – ближче до робочої руки
    public float tilt = 20f;         // нахил до користувача, °

    static readonly Color TabOn = new Color(0.2f, 0.55f, 0.95f);
    static readonly Color TabOff = new Color(0.16f, 0.2f, 0.27f);

    // Ліва кнопка меню або Y / B – симулятор і контролери без кнопки меню
    static readonly string[] Bindings =
    {
        "<XRController>{LeftHand}/{MenuButton}",
        "<XRController>{LeftHand}/{SecondaryButton}",
        "<XRController>{RightHand}/{SecondaryButton}",
        "<Keyboard>/tab",
    };

    InputAction toggle;
    int page;

    void Awake()
    {
        toggle = new InputAction("Планшет", InputActionType.Button);
        foreach (var b in Bindings) toggle.AddBinding(b);
        toggle.performed += _ => Toggle();
        for (int i = 0; i < tabs.Length; i++)
        {
            int n = i;
            tabs[i].onClick.AddListener(() => ShowPage(n));
        }
    }

    void OnEnable() => toggle.Enable();
    void OnDisable() => toggle.Disable();

    void Start()
    {
        ShowPage(0);
        tablet.SetActive(false);
        Invoke(nameof(Open), 1f);   // після старту голова вже відстежується
    }

    public void Toggle()
    {
        if (tablet.activeSelf) Close();
        else Open();
    }

    public void Open()
    {
        PlaceInFront();
        tablet.SetActive(true);
        EventLog.Add("Планшет відкрито");
    }

    public void Close()
    {
        tablet.SetActive(false);
        EventLog.Add("Планшет закрито");
    }

    // Ставимо планшет перед поглядом на рівні грудей, екраном до користувача
    void PlaceInFront()
    {
        var fwd = Vector3.ProjectOnPlane(head.forward, Vector3.up);
        if (fwd.sqrMagnitude < 0.01f) fwd = head.up;
        fwd.Normalize();
        var right = Vector3.Cross(Vector3.up, fwd);
        var pos = head.position + fwd * distance + right * side + Vector3.down * drop;
        var rot = Quaternion.LookRotation(fwd) * Quaternion.Euler(tilt, 0f, 0f);
        tablet.transform.SetPositionAndRotation(pos, rot);
    }

    public void ShowPage(int n)
    {
        page = n;
        for (int i = 0; i < pages.Length; i++) pages[i].SetActive(i == n);
        for (int i = 0; i < tabs.Length; i++) tabs[i].image.color = i == n ? TabOn : TabOff;
    }

    public int Page => page;
}
