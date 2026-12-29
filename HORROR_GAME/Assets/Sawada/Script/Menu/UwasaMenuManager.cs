using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class UwasaMenuManager : MonoBehaviour
{
    [SerializeField] private GameObject m_objects;
    [SerializeField] private Animator m_animator;
    [SerializeField] private List<TextMeshProUGUI> m_texts;

    [Header("menu.animの区間再生（未設定なら従来のスマートフォン表示）")]
    [SerializeField] private Animator m_menuAnimator;
    [SerializeField] private AnimationClip m_menuClip;

    private const float OpenEndFrame = 31f;
    private const float CloseStartFrame = 79f;
    private const float CloseEndFrame = 102f;

    private enum MenuState { Hidden, Opening, Visible, Closing }
    private MenuState m_state;
    private bool m_viewMode;
    private bool m_useMenuClip;
    private float m_frame;
    private Image m_maskImage;
    private float m_maskAlpha;

    private void Awake()
    {
        m_useMenuClip = m_menuAnimator != null && m_menuClip != null;
        if (m_useMenuClip)
        {
            // menu.anim のフェードを適用する前に、Inspector の不透明度を保存する。
            if (m_objects != null)
            {
                var mask = m_objects.transform.Find("mask");
                if (mask != null && mask.TryGetComponent(out m_maskImage))
                    m_maskAlpha = m_maskImage.color.a;
            }

            // SampleAnimationだけで値を適用し、Animatorの自動再生による上書きを防ぐ。
            m_menuAnimator.enabled = false;
            if (m_animator != null && m_animator != m_menuAnimator)
                m_animator.enabled = false;
        }
    }

    private void OnEnable()
    {
        m_viewMode = false;
        m_state = MenuState.Hidden;
        m_frame = 0f;
        if (m_useMenuClip) SampleFrame();
        if (m_objects != null) m_objects.SetActive(false);
    }

    private void Update()
    {
        if (TutorialUIController.IsTutorialOpen) return;

        if (Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame)
            SetView();
    }

    private void LateUpdate()
    {
        if (!m_useMenuClip || (m_state != MenuState.Opening && m_state != MenuState.Closing))
            return;

        float endFrame = m_state == MenuState.Opening ? OpenEndFrame : CloseEndFrame;
        m_frame = Mathf.Min(endFrame, m_frame + Time.unscaledDeltaTime * m_menuClip.frameRate);
        SampleFrame();
        if (m_frame < endFrame) return;

        if (m_state == MenuState.Opening)
            m_state = MenuState.Visible; // 31フレームの画像・α値をそのまま保持。
        else
        {
            m_state = MenuState.Hidden;
            m_objects.SetActive(false); // 102フレームを反映してから非表示。
        }
    }

    // TabまたはButtonのOnClickから表示を切り替える。
    public void SetView()
    {
        if (m_objects == null) return;
        m_viewMode = !m_viewMode;

        if (!m_useMenuClip)
        {
            // menu.animを割り当てていない既存Prefabの表示方法を維持する。
            m_objects.SetActive(m_viewMode);
            if (m_viewMode && m_animator != null)
                m_animator.SetTrigger("PullSmartPhone");
            return;
        }

        m_objects.SetActive(true);
        m_frame = m_viewMode ? 0f : CloseStartFrame;
        m_state = m_viewMode ? MenuState.Opening : MenuState.Closing;
        SampleFrame();
    }

    private void SampleFrame()
    {
        m_menuClip.SampleAnimation(m_menuAnimator.gameObject, m_frame / m_menuClip.frameRate);
        if (m_maskImage == null) return;

        var color = m_maskImage.color;
        color.a = Mathf.Clamp01(color.a) * m_maskAlpha;
        m_maskImage.color = color;
    }

    private void OnDisable()
    {
        m_viewMode = false;
        m_state = MenuState.Hidden;
        if (m_objects != null) m_objects.SetActive(false);
    }

    public bool GetViewFlag() 
    {
        return m_viewMode;
    }
}
