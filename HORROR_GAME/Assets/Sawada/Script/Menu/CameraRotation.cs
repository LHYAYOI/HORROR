using UnityEngine;

public class CameraRotation : MonoBehaviour
{
    [SerializeField] private float m_speed = 3.0f;

    void Update()
    {
        transform.Rotate(Vector3.up, m_speed * Time.deltaTime);
    }
}
