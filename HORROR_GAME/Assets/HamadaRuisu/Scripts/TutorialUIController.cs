using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

[Serializable]
public class TutorialPageData
{
    [Header("左側の説明動画（設定すると動画が優先再生）")]
    [SerializeField] private VideoClip m_tutorialVideo;

    [Header("左側の説明画像（動画が未設定のときに表示）")]
    [SerializeField] private Sprite m_tutorialImage;

    [Header("右側の説明文")]
    [TextArea(3, 8)]
    [SerializeField] private string m_description;

    public VideoClip TutorialVideo => m_tutorialVideo;
    public Sprite TutorialImage => m_tutorialImage;
    public string Description => m_description;

    public TutorialPageData() { }

    public TutorialPageData(Sprite tutorialImage, string description, VideoClip tutorialVideo = null)
    {
        m_tutorialVideo = tutorialVideo;
        m_tutorialImage = tutorialImage;
        m_description = description;
    }
}

public class TutorialUIController : MonoBehaviour
{
    public static bool IsTutorialOpen { get; private set; }

    [Header("UIルート")]
    [SerializeField] private GameObject m_tutorialRoot;

    [Header("表示コンテンツ")]
    [SerializeField] private Image m_tutorialImage;
    [SerializeField] private RawImage m_tutorialVideoImage;
    [SerializeField] private VideoPlayer m_videoPlayer;
    [SerializeField] private bool m_muteVideo = true;
    [SerializeField] private TMP_Text m_descriptionText;

    [Header("フェードイン設定")]
    [SerializeField] private CanvasGroup m_tutorialCanvasGroup;
    [SerializeField, Min(0f)] private float m_showDelay = 2f;
    [SerializeField, Min(0f)] private float m_fadeInDuration = 0.6f;

    [Header("操作ボタン")]
    [SerializeField] private Button m_prevButton;
    [SerializeField] private Button m_nextButton;
    [SerializeField] private Button m_closeButton;

    [Header("ページインジケーター（下の点）")]
    [SerializeField] private List<Image> m_pageDots = new List<Image>();
    [SerializeField] private Color m_activeDotColor = new Color(1f, 1f, 1f, 1f);
    [SerializeField] private Color m_inactiveDotColor = new Color(1f, 1f, 1f, 0.35f);

    [Header("チュートリアルページ一覧")]
    [SerializeField] private List<TutorialPageData> m_pages = new List<TutorialPageData>
    {
        new TutorialPageData(null, "このゲームは街を歩き\n「街の噂」の正体を全て撮影する\nゲームです。"),
        new TutorialPageData(null, "右クリックでカメラを構え\n怪異を捉え続けることで\n撮影することができます。"),
        new TutorialPageData(null, "敵に見つかったら近くの場所に\n隠れてやり過ごしましょう。\nMキーで地図、Tabキーでメニューを開けます。")
    };

    private int m_currentPageIndex = 0;
    private RenderTexture m_videoRenderTexture;
    private Vector2 m_videoMaxSize = new Vector2(580f, 340f);
    private VideoClip m_preparingClip;
    private Coroutine m_showCoroutine;

    private void Awake()
    {
        if (m_tutorialRoot == null)
        {
            m_tutorialRoot = gameObject;
        }

        if (m_tutorialCanvasGroup == null && m_tutorialRoot != null)
        {
            m_tutorialCanvasGroup = m_tutorialRoot.GetComponent<CanvasGroup>();
            if (m_tutorialCanvasGroup == null)
            {
                m_tutorialCanvasGroup = m_tutorialRoot.AddComponent<CanvasGroup>();
            }
        }

        if (m_tutorialVideoImage != null)
        {
            m_videoMaxSize = m_tutorialVideoImage.rectTransform.sizeDelta;
            m_tutorialVideoImage.gameObject.SetActive(false);
        }

        SetupVideoPlayer();

        if (m_pages != null && m_pages.Count > 0)
        {
            IsTutorialOpen = true;
            SetCanvasGroupState(0f, false);
            if (m_tutorialRoot != null && m_tutorialRoot != gameObject)
            {
                m_tutorialRoot.SetActive(false);
            }
        }
    }

    private void Start()
    {
        BindButtons();

        if (m_pages == null || m_pages.Count == 0)
        {
            CloseTutorial();
            return;
        }

        StartDelayedShowTutorial();
    }

    private void OnDestroy()
    {
        IsTutorialOpen = false;

        if (m_showCoroutine != null)
        {
            StopCoroutine(m_showCoroutine);
            m_showCoroutine = null;
        }

        if (m_videoPlayer != null)
        {
            m_videoPlayer.prepareCompleted -= OnVideoPrepared;
        }

        StopVideo();
        ReleaseVideoRenderTexture();
    }

    private void SetCanvasGroupState(float alpha, bool interactable)
    {
        if (m_tutorialCanvasGroup == null)
        {
            return;
        }

        m_tutorialCanvasGroup.alpha = alpha;
        m_tutorialCanvasGroup.interactable = interactable;
        m_tutorialCanvasGroup.blocksRaycasts = interactable;
    }

    private void StartDelayedShowTutorial()
    {
        if (m_showCoroutine != null)
        {
            StopCoroutine(m_showCoroutine);
        }

        m_showCoroutine = StartCoroutine(ShowTutorialAfterDelayCoroutine());
    }

    private IEnumerator ShowTutorialAfterDelayCoroutine()
    {
        IsTutorialOpen = true;
        SetCanvasGroupState(0f, false);

        if (m_tutorialRoot != null && m_tutorialRoot != gameObject)
        {
            m_tutorialRoot.SetActive(false);
        }

        if (m_showDelay > 0f)
        {
            yield return new WaitForSecondsRealtime(m_showDelay);
        }

        ShowTutorial(m_fadeInDuration > 0f);

        if (m_fadeInDuration > 0f && m_tutorialCanvasGroup != null)
        {
            float elapsed = 0f;
            SetCanvasGroupState(0f, false);

            while (elapsed < m_fadeInDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / m_fadeInDuration);
                float eased = Mathf.SmoothStep(0f, 1f, t);
                m_tutorialCanvasGroup.alpha = eased;
                yield return null;
            }

            SetCanvasGroupState(1f, true);
        }
        else
        {
            SetCanvasGroupState(1f, true);
        }

        m_showCoroutine = null;
    }

    private void SetupVideoPlayer()
    {
        if (m_videoPlayer == null)
        {
            m_videoPlayer = GetComponent<VideoPlayer>();
        }

        if (m_videoPlayer == null)
        {
            return;
        }

        m_videoPlayer.playOnAwake = false;
        m_videoPlayer.isLooping = true;
        m_videoPlayer.waitForFirstFrame = true;
        m_videoPlayer.renderMode = VideoRenderMode.RenderTexture;
        m_videoPlayer.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
        m_videoPlayer.audioOutputMode = m_muteVideo
            ? VideoAudioOutputMode.None
            : VideoAudioOutputMode.Direct;

        m_videoPlayer.prepareCompleted -= OnVideoPrepared;
        m_videoPlayer.prepareCompleted += OnVideoPrepared;
    }

    private void BindButtons()
    {
        if (m_prevButton != null)
        {
            m_prevButton.onClick.RemoveListener(ShowPreviousPage);
            m_prevButton.onClick.AddListener(ShowPreviousPage);
        }

        if (m_nextButton != null)
        {
            m_nextButton.onClick.RemoveListener(ShowNextPage);
            m_nextButton.onClick.AddListener(ShowNextPage);
        }

        if (m_closeButton != null)
        {
            m_closeButton.onClick.RemoveListener(CloseTutorial);
            m_closeButton.onClick.AddListener(CloseTutorial);
        }
    }

    public void ShowTutorial()
    {
        ShowTutorial(false);
    }

    private void ShowTutorial(bool startFadingIn)
    {
        IsTutorialOpen = true;
        m_currentPageIndex = 0;

        if (m_tutorialRoot != null)
        {
            m_tutorialRoot.SetActive(true);
        }

        SetCanvasGroupState(startFadingIn ? 0f : 1f, !startFadingIn);

        if (CursorManager.instance != null)
        {
            CursorManager.instance.EnableCursor();
        }
        else
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        UpdatePageView();
    }

    public void ShowPreviousPage()
    {
        if (m_pages == null || m_pages.Count == 0)
        {
            return;
        }

        if (m_currentPageIndex <= 0)
        {
            return;
        }

        m_currentPageIndex--;
        UpdatePageView();
    }

    public void ShowNextPage()
    {
        if (m_pages == null || m_pages.Count == 0)
        {
            return;
        }

        if (m_currentPageIndex >= m_pages.Count - 1)
        {
            return;
        }

        m_currentPageIndex++;
        UpdatePageView();
    }

    public void CloseTutorial()
    {
        IsTutorialOpen = false;

        if (m_showCoroutine != null)
        {
            StopCoroutine(m_showCoroutine);
            m_showCoroutine = null;
        }

        StopVideo();
        SetCanvasGroupState(0f, false);

        if (m_tutorialRoot != null)
        {
            m_tutorialRoot.SetActive(false);
        }
    }

    private void UpdatePageView()
    {
        if (m_pages == null || m_pages.Count == 0)
        {
            return;
        }

        m_currentPageIndex = Mathf.Clamp(m_currentPageIndex, 0, m_pages.Count - 1);
        TutorialPageData page = m_pages[m_currentPageIndex];

        if (m_descriptionText != null)
        {
            m_descriptionText.text = page.Description;
        }

        UpdateVisualContent(page);

        bool isFirstPage = m_currentPageIndex == 0;
        bool isLastPage = m_currentPageIndex == m_pages.Count - 1;

        if (m_prevButton != null)
        {
            m_prevButton.gameObject.SetActive(!isFirstPage);
        }

        if (m_nextButton != null)
        {
            m_nextButton.gameObject.SetActive(!isLastPage);
        }

        // 最終ページに到達したときだけ閉じるボタンを表示
        if (m_closeButton != null)
        {
            m_closeButton.gameObject.SetActive(isLastPage);
        }

        // 下の点の色の濃さを切り替え
        for (int i = 0; i < m_pageDots.Count; i++)
        {
            if (m_pageDots[i] == null)
            {
                continue;
            }

            bool isValidDot = i < m_pages.Count;
            m_pageDots[i].gameObject.SetActive(isValidDot);

            if (isValidDot)
            {
                m_pageDots[i].color = (i == m_currentPageIndex)
                    ? m_activeDotColor
                    : m_inactiveDotColor;
            }
        }
    }

    private void UpdateVisualContent(TutorialPageData page)
    {
        StopVideo();

        // 動画が設定されていれば動画ループ再生を優先
        if (page.TutorialVideo != null && m_videoPlayer != null && m_tutorialVideoImage != null)
        {
            if (m_tutorialImage != null)
            {
                m_tutorialImage.gameObject.SetActive(false);
            }

            PlayVideo(page.TutorialVideo);
            return;
        }

        // 動画が未設定なら静止画を表示
        if (m_tutorialImage != null)
        {
            m_tutorialImage.gameObject.SetActive(true);
            m_tutorialImage.sprite = page.TutorialImage;
            // 画像未設定でも位置が分かるよう暗めのプレースホルダ表示にする
            m_tutorialImage.color = page.TutorialImage != null
                ? Color.white
                : new Color(0.1f, 0.1f, 0.1f, 0.7f);
        }
    }

    private void PlayVideo(VideoClip clip)
    {
        m_preparingClip = clip;
        m_videoPlayer.source = VideoSource.VideoClip;
        m_videoPlayer.clip = clip;
        m_videoPlayer.isLooping = true;
        m_videoPlayer.audioOutputMode = m_muteVideo
            ? VideoAudioOutputMode.None
            : VideoAudioOutputMode.Direct;

        m_videoPlayer.Prepare();
    }

    private void OnVideoPrepared(VideoPlayer source)
    {
        if (!IsTutorialOpen || source.clip == null || source.clip != m_preparingClip)
        {
            return;
        }

        int width = source.width > 0 ? (int)source.width : 1280;
        int height = source.height > 0 ? (int)source.height : 720;

        EnsureRenderTexture(width, height);
        source.targetTexture = m_videoRenderTexture;

        if (m_tutorialVideoImage != null)
        {
            m_tutorialVideoImage.texture = m_videoRenderTexture;
            m_tutorialVideoImage.color = Color.white;
            FitVideoRect(width, height);
            m_tutorialVideoImage.gameObject.SetActive(true);
        }

        source.Play();
    }

    private void FitVideoRect(int videoWidth, int videoHeight)
    {
        if (m_tutorialVideoImage == null || videoWidth <= 0 || videoHeight <= 0)
        {
            return;
        }

        float videoAspect = (float)videoWidth / videoHeight;
        float boxAspect = m_videoMaxSize.x / m_videoMaxSize.y;

        Vector2 fittedSize;
        if (videoAspect > boxAspect)
        {
            fittedSize = new Vector2(m_videoMaxSize.x, m_videoMaxSize.x / videoAspect);
        }
        else
        {
            fittedSize = new Vector2(m_videoMaxSize.y * videoAspect, m_videoMaxSize.y);
        }

        m_tutorialVideoImage.rectTransform.sizeDelta = fittedSize;
    }

    private void EnsureRenderTexture(int width, int height)
    {
        if (m_videoRenderTexture != null &&
            m_videoRenderTexture.width == width &&
            m_videoRenderTexture.height == height)
        {
            return;
        }

        ReleaseVideoRenderTexture();

        m_videoRenderTexture = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32);
        m_videoRenderTexture.Create();
    }

    private void StopVideo()
    {
        m_preparingClip = null;

        if (m_videoPlayer != null)
        {
            m_videoPlayer.Stop();
            m_videoPlayer.targetTexture = null;
            m_videoPlayer.clip = null;
        }

        if (m_tutorialVideoImage != null)
        {
            m_tutorialVideoImage.texture = null;
            m_tutorialVideoImage.gameObject.SetActive(false);
        }
    }

    private void ReleaseVideoRenderTexture()
    {
        if (m_videoRenderTexture != null)
        {
            m_videoRenderTexture.Release();
            Destroy(m_videoRenderTexture);
            m_videoRenderTexture = null;
        }
    }
}
