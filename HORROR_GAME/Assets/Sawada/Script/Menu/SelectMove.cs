using TMPro;
using UnityEngine;

public class SelectMove : MonoBehaviour
{
    [SerializeField] private RectTransform m_selectObject;

    [SerializeField, Min(0f)] private float m_verticalPadding = 4f;

    private void OnEnable()
    {
        if (m_selectObject != null && m_selectObject.parent == transform)
            FitSelectionHeight();
    }

    public void MoveSelectObject()
    {
        if (m_selectObject == null) return;
        m_selectObject.SetParent(transform);
        Debug.Log("êeÇ" + name + "Ç…ê›íË");
        m_selectObject.localPosition = new(m_selectObject.localPosition.x, 0f, 0f);
        FitSelectionHeight();
    }

    private void FitSelectionHeight()
    {
        var label = GetComponentInChildren<TextMeshProUGUI>(true);
        float scaleY = Mathf.Abs(m_selectObject.localScale.y);
        if (label == null || scaleY <= Mathf.Epsilon) return;

        // Both are children of the button. Compare heights in button space.
        float height = label.preferredHeight * Mathf.Abs(label.rectTransform.localScale.y);
        m_selectObject.SetSizeWithCurrentAnchors(
            RectTransform.Axis.Vertical, (height + 2f * m_verticalPadding) / scaleY);
    }
}
