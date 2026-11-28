using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Kabarık 3D press feedback: while a raised button is held, its sprite switches to the sunk version
/// and its content (icon + label) moves down by the same amount, so the face looks pushed in.
/// </summary>
public class PressSink : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    private RectTransform content;
    private ThemedGraphic face;
    private Selectable selectable;
    private float sunk;
    private ButtonSkin skin;

    public static void Add(GameObject go, RectTransform content)
    {
        var sink = go.AddComponent<PressSink>();
        sink.content = content;
        sink.face = go.GetComponent<ThemedGraphic>();
        sink.selectable = go.GetComponent<Selectable>();
        sink.skin = go.GetComponent<ButtonSkin>();
    }

    public void OnPointerDown(PointerEventData e)
    {
        if (sunk > 0 || face == null || (selectable != null && !selectable.IsInteractable()))
            return;
        sunk = Mathf.Round(face.Edge * 0.7f);
        face.Pressed = true;
        // A ButtonSkin places the content itself when the face is pressed.
        if (skin == null)
            Shift(-sunk);
    }

    public void OnPointerUp(PointerEventData e) => Release();
    public void OnPointerExit(PointerEventData e) => Release();
    private void OnDisable() => Release();

    private void Release()
    {
        if (sunk <= 0)
            return;
        if (skin == null)
            Shift(sunk);
        sunk = 0;
        if (face != null)
            face.Pressed = false;
    }

    private void Shift(float dy)
    {
        if (content == null)
            return;
        content.offsetMin += new Vector2(0, dy);
        content.offsetMax += new Vector2(0, dy);
    }
}
