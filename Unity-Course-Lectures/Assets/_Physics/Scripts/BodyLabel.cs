using UnityEngine;

/// <summary>
/// Draws a short text above an object, in screen space.
/// This is a teaching overlay made with IMGUI, so the scene needs no Canvas and no TextMeshPro assets.
/// </summary>
public class BodyLabel : MonoBehaviour
{
    [SerializeField] private Camera _camera;
    [SerializeField] private string _title = "Label";
    [SerializeField] private string _detail = "";
    [Tooltip("Where the label sits, relative to the object (world units). The text is drawn above this point.")]
    [SerializeField] private Vector3 _offset = new Vector3(0f, 1.6f, 0f);
    [Tooltip("Off: the label stays where the object started (a station). On: it follows the object.")]
    [SerializeField] private bool _follow;

    private Vector3 _anchor;
    private GUIStyle _titleStyle;
    private GUIStyle _detailStyle;

    private void Awake()
    {
        _anchor = transform.position;
    }

    private void OnGUI()
    {
        if (Event.current.type != EventType.Repaint || _camera == null) return;

        Vector3 world = (_follow ? transform.position : _anchor) + _offset;
        Vector3 screen = _camera.WorldToScreenPoint(world);
        if (screen.z <= 0f) return;

        int size = Mathf.Max(12, Screen.height / 38);
        EnsureStyles(size);

        float width = size * 14f;
        float x = screen.x - width * 0.5f;
        float y = Screen.height - screen.y - size * 2.4f;
        DrawShadowed(new Rect(x, y, width, size * 1.4f), _title, _titleStyle);
        if (!string.IsNullOrEmpty(_detail))
        {
            DrawShadowed(new Rect(x, y + size * 1.3f, width, size * 1.2f), _detail, _detailStyle);
        }
    }

    private void EnsureStyles(int size)
    {
        if (_titleStyle != null && _titleStyle.fontSize == size) return;

        _titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = size,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            clipping = TextClipping.Overflow
        };
        _titleStyle.normal.textColor = Color.white;

        _detailStyle = new GUIStyle(_titleStyle)
        {
            fontSize = Mathf.Max(10, Mathf.RoundToInt(size * 0.8f)),
            fontStyle = FontStyle.Normal
        };
        _detailStyle.normal.textColor = new Color(0.85f, 0.88f, 0.9f);
    }

    private static void DrawShadowed(Rect rect, string text, GUIStyle style)
    {
        Color original = style.normal.textColor;
        style.normal.textColor = new Color(0f, 0f, 0f, 0.85f);
        GUI.Label(new Rect(rect.x + 1.5f, rect.y + 1.5f, rect.width, rect.height), text, style);
        style.normal.textColor = original;
        GUI.Label(rect, text, style);
    }
}
