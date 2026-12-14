using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class CreditController : MonoBehaviour
{
    [Header("遷移先")]
    [SerializeField]
    private SceneReference m_titleSceneReference = new SceneReference();

    [SerializeField]
    private string m_fallbackTitleSceneName = "Title_Test";

    [Header("背景カメラ回転")]
    [SerializeField]
    private Transform m_cameraTransform;

    [SerializeField]
    private float m_cameraRotateSpeed = 1.0f;

    [Header("フェード")]
    [SerializeField]
    private CanvasGroup m_fadeCanvasGroup;

    [SerializeField, Min(0.0f)]
    private float m_fadeInDuration = 1.0f;

    [SerializeField, Min(0.0f)]
    private float m_fadeOutDuration = 0.8f;

    [Header("入力設定")]
    [SerializeField]
    private bool m_enableEscapeReturn = true;

    private bool m_loadingFlag;

    private void Start()
    {
        Time.timeScale = 1.0f;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        if (m_cameraTransform == null && Camera.main != null)
        {
            m_cameraTransform = Camera.main.transform;
        }

        if (m_fadeCanvasGroup != null)
        {
            StartCoroutine(FadeCoroutine(1.0f, 0.0f, m_fadeInDuration, true));
        }
    }

    private void Update()
    {
        if (m_cameraTransform != null && !Mathf.Approximately(m_cameraRotateSpeed, 0.0f))
        {
            m_cameraTransform.Rotate(Vector3.up, m_cameraRotateSpeed * Time.deltaTime, Space.World);
        }

        if (m_enableEscapeReturn && !m_loadingFlag && Input.GetKeyDown(KeyCode.Escape))
        {
            ReturnToTitle();
        }
    }

    public void ReturnToTitle()
    {
        if (m_loadingFlag)
        {
            return;
        }

        StartCoroutine(ReturnToTitleCoroutine());
    }

    private IEnumerator ReturnToTitleCoroutine()
    {
        m_loadingFlag = true;

        if (m_fadeCanvasGroup != null && m_fadeOutDuration > 0.0f)
        {
            yield return FadeCoroutine(0.0f, 1.0f, m_fadeOutDuration, false);
        }

        if (m_titleSceneReference != null && m_titleSceneReference.HasSceneFlag())
        {
            SceneManager.LoadScene(m_titleSceneReference.GetScenePath());
            yield break;
        }

        if (!string.IsNullOrEmpty(m_fallbackTitleSceneName))
        {
            SceneManager.LoadScene(m_fallbackTitleSceneName);
            yield break;
        }

        SceneManager.LoadScene(0);
    }

    private IEnumerator FadeCoroutine(
        float startAlpha,
        float endAlpha,
        float duration,
        bool deactivateAfterFade)
    {
        if (m_fadeCanvasGroup == null)
        {
            yield break;
        }

        m_fadeCanvasGroup.gameObject.SetActive(true);
        m_fadeCanvasGroup.blocksRaycasts = true;
        m_fadeCanvasGroup.alpha = startAlpha;

        if (duration <= 0.0f)
        {
            m_fadeCanvasGroup.alpha = endAlpha;
        }
        else
        {
            float timer = 0.0f;
            while (timer < duration)
            {
                timer += Time.unscaledDeltaTime;
                float rate = Mathf.Clamp01(timer / duration);
                m_fadeCanvasGroup.alpha = Mathf.Lerp(startAlpha, endAlpha, rate);
                yield return null;
            }

            m_fadeCanvasGroup.alpha = endAlpha;
        }

        if (deactivateAfterFade)
        {
            m_fadeCanvasGroup.blocksRaycasts = false;
            m_fadeCanvasGroup.gameObject.SetActive(false);
        }
    }
}
