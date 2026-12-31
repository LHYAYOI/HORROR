using UnityEngine;
using UnityEngine.Audio;

public class EnemyAudio : MonoBehaviour
{
    [SerializeField] AudioSource m_audioSource;
    [SerializeField] AudioData m_horrorAudio;

    [Header("距離減衰")]
    [SerializeField] float m_distanceDecay;

    private void Awake()
    {
        if (m_audioSource == null)
        {
            m_audioSource = GetComponent<AudioSource>();
        }
    }

    private void OnEnable()
    {
        PlayHorrorAudio();
    }

    private void OnDisable()
    {
        if (m_audioSource != null && m_audioSource.isPlaying)
        {
            m_audioSource.Stop();
        }
    }

    private void PlayHorrorAudio()
    {
        if (!m_audioSource || !m_horrorAudio) return;

        m_audioSource.clip = m_horrorAudio.GetAudioClip();
        m_audioSource.loop = m_horrorAudio.IsLoop();
        m_audioSource.volume = m_horrorAudio.GetVolume();

        if (m_audioSource.clip != null && !m_audioSource.isPlaying)
        {
            m_audioSource.Play();
        }
    }
}
