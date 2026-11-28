using UnityEngine;

/// <summary>Keeps this rect on top of a sibling (same anchors, size + Grow, shifted by Offset); used for shadows.</summary>
public class FollowRect : MonoBehaviour
{
    public RectTransform Target;
    public Vector2 Offset;
    public float Grow;

    private RectTransform self;
    private UnityEngine.UI.Graphic graphic;

    private void LateUpdate()
    {
        if (Target == null)
        {
            Destroy(gameObject);
            return;
        }
        if (self == null)
        {
            self = (RectTransform)transform;
            graphic = GetComponent<UnityEngine.UI.Graphic>();
        }

        self.anchorMin = Target.anchorMin;
        self.anchorMax = Target.anchorMax;
        self.pivot = Target.pivot;
        self.sizeDelta = Target.sizeDelta + new Vector2(Grow, Grow);
        self.anchoredPosition = Target.anchoredPosition + Offset;
        self.localScale = Target.localScale;
        self.localRotation = Target.localRotation; // tilted buttons keep their shadow under them
        // Hide only the picture: deactivating this object would also stop this update.
        if (graphic != null)
            graphic.enabled = Target.gameObject.activeInHierarchy;
    }
}
