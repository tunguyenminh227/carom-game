using UnityEngine;

/// <summary>
/// Mở danh sách bài học (task 26, 72) từ nút "Bài học" ở Menu chính, đóng về đó. Danh sách nằm trong prefab
/// Resources/LessonList (<see cref="LessonListView"/>), tạo lúc mở lần đầu nên đổi giao diện không phải sửa scene Menu.
/// </summary>
public class LessonSelectPanel : MonoBehaviour
{
    const string PrefabPath = "LessonList";

    [Tooltip("Danh sách ba thẻ của task 26 còn nằm trong scene Menu, bỏ lúc chạy. Dựng lại scene Menu thì để trống")]
    [SerializeField] GameObject panel;
    [Tooltip("Ẩn khi danh sách mở (nút Menu chính)")]
    [SerializeField] GameObject[] hideWhileOpen;

    LessonListView view;

    public bool IsOpen => view != null && view.gameObject.activeSelf;

    void Awake()
    {
        if (panel != null) Destroy(panel);
    }

    void Update()
    {
        // Nút quay lại của Android (Esc trong Editor).
        if (IsOpen && UnityEngine.InputSystem.Keyboard.current != null
            && UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame) Close();
    }

    public void Open()
    {
        if (view == null)
        {
            var prefab = Resources.Load<GameObject>(PrefabPath);
            if (prefab == null)
            {
                Debug.LogError("Thiếu prefab Resources/" + PrefabPath + ". Chạy menu Carom/Bài học/Dựng danh sách bài.");
                return;
            }
            view = Instantiate(prefab).GetComponent<LessonListView>();
            view.Closed += Close;
        }
        view.gameObject.SetActive(true);
        SetHidden(true);
    }

    public void Close()
    {
        if (view != null) view.gameObject.SetActive(false);
        SetHidden(false);
    }

    void SetHidden(bool hidden)
    {
        if (hideWhileOpen == null) return;
        foreach (GameObject go in hideWhileOpen) if (go != null) go.SetActive(!hidden);
    }
}
