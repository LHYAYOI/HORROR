using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class TitleController : MonoBehaviour
{
    [Header("‘JˆÚæ")]
    [SerializeField]
    private SceneReference m_nextSceneReference = new SceneReference();

    [Header("“ü—Íİ’è")]
    [SerializeField]
    private bool m_enableKeyboardStartFlag = true;

    private bool m_loadingFlag;



    [Header("ƒV[ƒ“‘JˆÚ")]
    [SerializeField] private Image m_backgroundImage;

    private bool m_seniFlag = false;

    private void Start()
    {
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        // Material‚ğ•¡»‚µ‚Ä“K‰
        m_backgroundImage.material = Instantiate(m_backgroundImage.material);
    }

    private void Update()
    {
        if (!m_enableKeyboardStartFlag || m_loadingFlag)
        {
            return;
        }

        // false‚È‚ç‘JˆÚ‰æ–Ê‚É‚µ‚È‚¢
        if (!m_seniFlag) return;

        // ‚±‚±‚ÅMaskPower‚ğ5•b‚©‚¯‚Ä0‚É‚·‚é‚æ‚¤‚É‚·‚é
        //m_backgroundImage.material.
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
                "TitleControllerF‘JˆÚæƒV[ƒ“‚ªİ’è‚³‚ê‚Ä‚¢‚Ü‚¹‚ñB");

            return;
        }

        m_loadingFlag = true;

        SceneManager.LoadScene(
            m_nextSceneReference.GetScenePath());
    }

    public void GameSeni()
    {
        m_seniFlag = true;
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