using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections.Generic;
using System;

public class TitleController : MonoBehaviour
{
    [Header("入力設定")]
    [SerializeField]
    private bool m_enableKeyboardStartFlag = true;

    private bool m_loadingFlag;



    [Header("シーン遷移")]
    [SerializeField] private Image m_backgroundImage;
    [SerializeField] private List<Image> m_alphaImage;
    [SerializeField] private Image m_blackImage;

    [Header("フェード設定（秒）")]
    [SerializeField, Min(0f)] private float m_alphaFadeDuration = 4.5f;
    [Tooltip("シーン遷移開始から暗転を始めるまでの秒数")]
    [SerializeField, Min(0f)] private float m_blackFadeDelay = 3.5f;
    [SerializeField, Min(0f)] private float m_blackFadeDuration = 1f;

    private static readonly int MaskPowerId = Shader.PropertyToID("_Mask_Power");
    private const float MaskTransitionDuration = 4.5f;

    private Material m_backgroundMaterial;
    private string m_transitionSceneName;
    private float m_initialMaskPower;
    private float m_transitionElapsed;
    private bool m_seniFlag = false;

    private void Start()
    {
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        SetAlpha(m_blackImage, 0f);

        // Materialを複製して適応
        if (m_backgroundImage == null) return;
        m_backgroundMaterial = Instantiate(m_backgroundImage.material);
        m_backgroundImage.material = m_backgroundMaterial;
    }

    private void Update()
    {
        if (!m_enableKeyboardStartFlag || !m_seniFlag ||
            m_loadingFlag || m_backgroundMaterial == null)
        {
            return;
        }

        // MaskPower変える
        m_transitionElapsed += Time.deltaTime;
        float progress = Mathf.Clamp01(m_transitionElapsed / MaskTransitionDuration);
        m_backgroundMaterial.SetFloat(MaskPowerId, Mathf.Lerp(m_initialMaskPower, 0f, progress));

        float alphaProgress = FadeProgress(m_transitionElapsed, m_alphaFadeDuration);
        foreach (var image in m_alphaImage)
        {
            SetAlpha(image, 1f - alphaProgress);
        }

        float blackProgress = FadeProgress(m_transitionElapsed - m_blackFadeDelay, m_blackFadeDuration);
        SetAlpha(m_blackImage, blackProgress);

        if (blackProgress >= 1f)
        {
            StartGame();
        }
    }

    private static float FadeProgress(float elapsed, float duration)
    {
        if (elapsed < 0f) return 0f;
        return duration <= 0f ? 1f : Mathf.Clamp01(elapsed / duration);
    }

    private static void SetAlpha(Image image, float alpha)
    {
        if (image == null) return;
        var color = image.color;
        color.a = alpha;
        image.color = color;
    }

    public void StartGame()
    {
        if (m_loadingFlag || string.IsNullOrEmpty(m_transitionSceneName))
        {
            return;
        }

        m_loadingFlag = true;
        SceneManager.LoadScene(m_transitionSceneName);
    }

    public void GameSeni(String SceneName)
    {
        if (m_seniFlag || m_loadingFlag || m_backgroundMaterial == null ||
            !m_backgroundMaterial.HasProperty(MaskPowerId))
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(SceneName))
        {
            Debug.LogError("TitleController：遷移先のシーン名が未設定です。", this);
            return;
        }

        SceneName = SceneName.Trim();
        if (!Application.CanStreamedLevelBeLoaded(SceneName))
        {
            Debug.LogError($"TitleController：シーン「{SceneName}」を読み込めません。シーン名とビルド設定を確認してください。", this);
            return;
        }

        m_transitionSceneName = SceneName;
        m_initialMaskPower = m_backgroundMaterial.GetFloat(MaskPowerId);
        m_transitionElapsed = 0f;
        m_seniFlag = true;
    }


    private void OnDestroy()
    {
        if (m_backgroundMaterial != null)
        {
            Destroy(m_backgroundMaterial);
        }
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}