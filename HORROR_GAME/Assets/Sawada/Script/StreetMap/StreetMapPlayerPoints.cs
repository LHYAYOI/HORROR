using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>現在のエリアのPoint_へFootPrintを移動し、移動先の方向へ向ける。</summary>
[RequireComponent(typeof(CanvasGroup))]
public class StreetMapPlayerPoints : MonoBehaviour
{
    [SerializeField] private StreetMapManager m_streetMap;
    [SerializeField] private PlayerController m_player;
    [SerializeField] private AreaManager m_areaManager;
    [Tooltip("移動させる画像。未設定なら同階層または子のFootPrintを使用する。")]
    [SerializeField] private RectTransform m_footPrint;
    [Tooltip("例：エリアAではPoint_Aの位置へ移動する。")]
    [SerializeField] private string m_pointPrefix = "Point_";

    private readonly Dictionary<string, Transform> m_points =
        new Dictionary<string, Transform>(StringComparer.OrdinalIgnoreCase);
    private CanvasGroup m_group;
    private Transform m_selectedPoint;
    private Quaternion m_upRotation;
    private string m_lastMissingArea;

    private void Awake()
    {
        m_group = GetComponent<CanvasGroup>();
        m_group.alpha = 0f;
        m_group.interactable = false;
        m_group.blocksRaycasts = false;

        if (m_footPrint == null)
        {
            Transform footPrint = transform.Find("FootPrint");
            if (footPrint == null && transform.parent != null)
                footPrint = transform.parent.Find("FootPrint");
            if (footPrint != null) m_footPrint = footPrint as RectTransform;
        }

        // Point_は位置の目印として残し、画像は表示しない。
        foreach (Transform child in transform)
        {
            if (child == m_footPrint || !child.name.StartsWith(m_pointPrefix, StringComparison.OrdinalIgnoreCase))
                continue;
            child.gameObject.SetActive(false);
            string areaName = child.name.Substring(m_pointPrefix.Length).Trim();
            if (!m_points.TryAdd(areaName, child))
                Debug.LogWarning($"StreetMap: 現在地マーカーの名前が重複しています: {child.name}", this);
        }

        if (m_footPrint == null)
        {
            Debug.LogWarning("StreetMap: 移動させるFootPrintを設定してください。", this);
            return;
        }

        if (m_footPrint.parent != transform)
        {
            // 現在のシーンでは兄弟。親CanvasがScale 0でも座標変換が壊れないよう
            // ワールド座標を経由せず、画像の大きさと向きを維持して子にする。
            if (m_footPrint.parent == transform.parent)
            {
                Vector3 scale = m_footPrint.localScale;
                Vector3 parentScale = transform.localScale;
                Quaternion rotation = Quaternion.Inverse(transform.localRotation) * m_footPrint.localRotation;
                m_footPrint.SetParent(transform, false);
                m_footPrint.localRotation = rotation;
                m_footPrint.localScale = new Vector3(
                    parentScale.x != 0f ? scale.x / parentScale.x : scale.x,
                    parentScale.y != 0f ? scale.y / parentScale.y : scale.y,
                    parentScale.z != 0f ? scale.z / parentScale.z : scale.z);
            }
            else
                m_footPrint.SetParent(transform, true);
        }

        // 設定済みの画像の向き（回転値を含む）を「上向き」とする。
        m_upRotation = m_footPrint.localRotation;
        m_footPrint.SetAsLastSibling();
        Image image = m_footPrint.GetComponent<Image>();
        if (image != null) image.raycastTarget = false;
        m_footPrint.gameObject.SetActive(false);
    }

    private void Start()
    {
        if (m_streetMap == null) m_streetMap = FindFirstObjectByType<StreetMapManager>();
        if (m_player == null) m_player = FindFirstObjectByType<PlayerController>();
        if (m_areaManager == null) m_areaManager = FindFirstObjectByType<AreaManager>();
        if (m_streetMap == null || m_player == null || m_areaManager == null)
            Debug.LogWarning("StreetMap: 現在地表示のMap・Player・AreaManagerの参照を設定してください。", this);
    }

    private void LateUpdate()
    {
        m_group.alpha = m_streetMap != null ? m_streetMap.MapAlpha : 0f;
        if (m_footPrint == null) return;

        Transform nextPoint = null;
        // 地図が閉じていても前回の地点を記録し、開き直したときの向きを保つ。
        if (m_player != null && m_areaManager != null)
        {
            MapData map = m_areaManager.GetMapData();
            AreaController area = map != null ? map.GetArea(m_player.GetCurrentIndex()) : null;
            string areaName = area != null ? area.GetAreaName()?.Trim() : null;
            if (!string.IsNullOrEmpty(areaName))
            {
                if (m_points.TryGetValue(areaName, out nextPoint))
                    m_lastMissingArea = null;
                else if (m_lastMissingArea != areaName)
                {
                    Debug.LogWarning($"StreetMap: 現在地に対応する{m_pointPrefix}{areaName}がありません。", this);
                    m_lastMissingArea = areaName;
                }
            }
        }

        m_footPrint.gameObject.SetActive(nextPoint != null);
        if (nextPoint == null) return;

        if (m_selectedPoint == null)
        {
            // 地図の上はワールドの -X（Yaw 270°）。右旋回は地図上で時計回り。
            const float mapUpYaw = 270f;
            float angle = mapUpYaw - m_player.FacingYaw;
            m_footPrint.localRotation = Quaternion.AngleAxis(angle, Vector3.forward) * m_upRotation;
        }
        else if (nextPoint != m_selectedPoint)
        {
            Vector2 direction = nextPoint.localPosition - m_selectedPoint.localPosition;
            if (direction.sqrMagnitude > 0.0001f)
            {
                float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
                m_footPrint.localRotation = Quaternion.AngleAxis(angle, Vector3.forward) * m_upRotation;
            }
        }

        // 同じ親のローカル座標なので、Canvasや地図の拡大縮小の影響を受けない。
        m_footPrint.localPosition = nextPoint.localPosition;
        m_selectedPoint = nextPoint;
    }

    private void OnDisable()
    {
        if (m_group != null) m_group.alpha = 0f;
        if (m_footPrint != null) m_footPrint.gameObject.SetActive(false);
    }
}
