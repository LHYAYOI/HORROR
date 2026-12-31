using UnityEngine;

public class EnemyView : MonoBehaviour
{
    [SerializeField] GameObject m_enemyVisual;

    private void Awake()
    {
        Hide();
    }

    public void Show()
    {
        if (m_enemyVisual != null)
        {
            m_enemyVisual.SetActive(true);
        }
    }

    public void Hide()
    {
        if (m_enemyVisual != null)
        {
            m_enemyVisual.SetActive(false);
        }
    }
}
