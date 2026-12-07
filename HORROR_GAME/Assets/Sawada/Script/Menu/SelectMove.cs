using UnityEngine;

public class SelectMove : MonoBehaviour
{
    [SerializeField] private RectTransform m_selectObject;

    public void MoveSelectObject()
    {
        m_selectObject.SetParent(transform);
        Debug.Log("êeÇ" + name + "Ç…ê›íË");
        m_selectObject.localPosition = new(m_selectObject.localPosition.x, 10f, 0f);
    }
}
