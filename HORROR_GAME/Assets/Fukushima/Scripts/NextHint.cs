using UnityEngine;

public class NextHintFloat : MonoBehaviour
{
    [SerializeField] private RectTransform m_rectTransform;

    [SerializeField] private float m_moveAmount = 8.0f;
    [SerializeField] private float m_speed = 2.0f;

    private Vector2 m_startAnchoredPosition;

    private void Awake()
    {
        if (m_rectTransform == null)
        {
            m_rectTransform = GetComponent<RectTransform>();
        }

        if (m_rectTransform == null)
        {
            enabled = false;
            return;
        }

        m_startAnchoredPosition = m_rectTransform.anchoredPosition;
    }

    private void Update()
    {
        float offsetY =
            Mathf.Sin(Time.unscaledTime * m_speed) * m_moveAmount;

        m_rectTransform.anchoredPosition =
            m_startAnchoredPosition + new Vector2(0.0f, offsetY);
    }
}