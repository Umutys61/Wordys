using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Keeps a scroll list's content at least as tall as its viewport, so a short page stays centred
/// (by its layout's alignment) and a long one scrolls.
/// </summary>
[RequireComponent(typeof(LayoutElement))]
public class FillViewport : MonoBehaviour
{
    private LayoutElement element;
    private RectTransform viewport;

    private void Awake()
    {
        element = GetComponent<LayoutElement>();
        viewport = (RectTransform)transform.parent;
    }

    private void LateUpdate()
    {
        float height = viewport.rect.height;
        if (!Mathf.Approximately(element.minHeight, height))
            element.minHeight = height;
    }
}
