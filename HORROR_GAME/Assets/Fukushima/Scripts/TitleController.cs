using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections.Generic;

public class TitleController : MonoBehaviour
{
    [Header("遷移先")]
    [SerializeField]
    private SceneReference m_nextSceneReference = new SceneReference();

    [Header("入力設定")]
    [SerializeField]
    private bool m_enableKeyboardStartFlag = true;

    private bool m_loadingFlag;



    [Header("シーン遷移")]
    [SerializeField] private Image m_backgroundImage;
    [SerializeField] private List<Image> m_alphaImage;

    private static readonly int MaskPowerId = Shader.PropertyToID("_Mask_Power");
    private const float MaskTransitionDuration = 5f;

    private Material m_backgroundMaterial;
    private float m_initialMaskPower;
    private float m_transitionElapsed;
    private bool m_seniFlag = false;

    private void Start()
    {
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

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

        // m_alphaImageのアルファ値を変える
        foreach (var image in m_alphaImage)
        {
            if (image != null)
            {
                var color = image.color;
                color.a = Mathf.Lerp(1f, 0f, progress);
                image.color = color;
            }
        }

        if (progress >= 1f)
        {
            StartGame();
        }
    }

    public void StartGame()
    {
        if (m_loadingFlag)
        {
            return;
        }

        if (m_nextSceneReference == null ||
            !m_nextSceneReference.HasSceneFlag())
        {
            Debug.LogError(
                "TitleController：遷移先シーンが設定されていません。");

            return;
        }

        m_loadingFlag = true;

        SceneManager.LoadScene(
            m_nextSceneReference.GetScenePath());
    }

    public void GameSeni()
    {
        if (m_seniFlag || m_loadingFlag || m_backgroundMaterial == null ||
            !m_backgroundMaterial.HasProperty(MaskPowerId))
        {
            return;
        }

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