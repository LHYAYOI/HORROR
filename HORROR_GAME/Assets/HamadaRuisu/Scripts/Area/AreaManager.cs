using UnityEditor;
using UnityEngine;

public class AreaManager : MonoBehaviour
{
    [SerializeField] MapData m_MapData;
    [SerializeField] PlayerController m_PlayerController;

    private void Awake()
    {
        for (int y = 0; y < m_MapData.GetHeight(); y++)
        {
            for (int x = 0; x < m_MapData.GetWidth(); x++)
            {
                AreaController area = m_MapData.GetArea(new Vector2Int(x, y));
                if (area != null)
                {
                    area.SetAreaPosition(new Vector2Int(x, y));
                }
            }
        }
    }

    public MapData GetMapData()
    {
        return m_MapData;
    }
}
