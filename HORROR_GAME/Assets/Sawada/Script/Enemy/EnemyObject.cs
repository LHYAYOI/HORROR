using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class EnemyObject : MonoBehaviour
{
    DefaultEnemy m_defaultEnemy;
    StateMachine m_enemyStateMachine;
    [SerializeField] Vector2Int m_currentAreaIndex;
    [SerializeField] Vector2Int m_lastTarget;
    [SerializeField] EnemyMove m_enemyMove;

    AreaManager m_areaManager;
    [SerializeField] Vector2Int m_targetPosition;
    [Header("追跡時の移動量確率（%）")]
    [SerializeField, Range(0f, 100f)] float m_chaseOneStepRate = 70f;
    [Header("距離2以上からの急接近時に距離1で一度止まる猶予")]
    [SerializeField] bool m_stopAtDistanceOneBeforeKill = true;
    StateMachine m_playerState;
    PlayerController m_playerController;
    bool m_checkHidePositionFlag = false;
    bool m_isChasingPlayer = false;
    bool m_wasAdjacentToPlayer = false;

    SpriteRenderer m_visualSpriteRenderer;
    Animator m_visualAnimator;
    AnimatorOverrideController m_overrideController;
    AnimationClip m_baseAnimationClip;
    AnimationClip m_currentAnimationClip;
    bool m_needsAnimRestart = false;


    void Start()
    {
        m_enemyStateMachine = GetComponent<StateMachine>();
        SetupVisualComponents();
        Debug.Log(m_enemyStateMachine);
    }

    private void Update()
    {
        if (m_needsAnimRestart && m_visualAnimator != null && m_visualAnimator.isActiveAndEnabled)
        {
            m_visualAnimator.Play(0, 0, 0f);
            m_needsAnimRestart = false;
        }

        if (Keyboard.current.rKey.wasPressedThisFrame)
        {
            Debug.Log("P : " + m_playerController.GetCurrentIndex());
            Debug.Log("E : " + m_currentAreaIndex);
            Teleport(0,0);
            Debug.Log("テレポート後 : " + m_currentAreaIndex);
        }
        if (Keyboard.current.tKey.wasPressedThisFrame)
        {
            List<Vector2Int> path = m_enemyMove.FindPath(m_currentAreaIndex, m_targetPosition);
            foreach (var item in path)
            {
                Debug.Log($"{m_areaManager.GetMapData().GetArea(m_currentAreaIndex).name} {item}");
            }
        }
    }

    public void ChaseTarget()
    {
        m_defaultEnemy.CanChaseTarget(m_currentAreaIndex, m_playerController.GetCurrentIndex(), m_areaManager.GetMapData());
    }


    public void Init(DefaultEnemy date)
    {
        m_enemyStateMachine = GetComponent<StateMachine>();
        m_playerState = GameObject.Find("Player").GetComponent<StateMachine>();
        m_playerController = GameObject.Find("Player").GetComponent<PlayerController>();
        m_areaManager = FindFirstObjectByType<AreaManager>();

        m_defaultEnemy = date;
        name = date.name;
        m_currentAreaIndex = date.GetSpawnPosition();
        m_isChasingPlayer = false;
        m_wasAdjacentToPlayer = false;

        SetupVisualComponents();
        NextPositionDecide();
        SetPositionFromPlayer();
    }

    private void SetupVisualComponents()
    {
        if (m_visualSpriteRenderer == null || m_visualAnimator == null)
        {
            Transform ghostTransform = transform.Find("ghost");
            if (ghostTransform != null)
            {
                if (m_visualSpriteRenderer == null)
                {
                    m_visualSpriteRenderer = ghostTransform.GetComponentInChildren<SpriteRenderer>(true);
                }

                if (m_visualAnimator == null)
                {
                    m_visualAnimator = ghostTransform.GetComponentInChildren<Animator>(true);
                }
            }
            else
            {
                if (m_visualSpriteRenderer == null)
                {
                    m_visualSpriteRenderer = GetComponentInChildren<SpriteRenderer>(true);
                }

                if (m_visualAnimator == null)
                {
                    m_visualAnimator = GetComponentInChildren<Animator>(true);
                }
            }
        }

        if (m_visualAnimator != null && m_overrideController == null && m_visualAnimator.runtimeAnimatorController != null)
        {
            if (m_visualAnimator.runtimeAnimatorController is AnimatorOverrideController existingOverride)
            {
                m_overrideController = new AnimatorOverrideController(existingOverride.runtimeAnimatorController);
            }
            else
            {
                m_overrideController = new AnimatorOverrideController(m_visualAnimator.runtimeAnimatorController);
            }

            AnimationClip[] clips = m_overrideController.runtimeAnimatorController.animationClips;
            if (clips != null && clips.Length > 0)
            {
                m_baseAnimationClip = clips[0];
            }

            m_visualAnimator.runtimeAnimatorController = m_overrideController;
        }
    }

    // 瞬間移動
    public bool Teleport(int x, int y)
    {
        if (m_areaManager == null || m_playerController == null || m_defaultEnemy == null)
        {
            return false;
        }

        Debug.Log(x+" "+y);

        MapData mapData = m_areaManager.GetMapData();
        Vector2Int destination = new Vector2Int(x, y);
        if (mapData == null || mapData.GetArea(destination) == null ||
            !CheckEnemyMovePosition(destination))
        {
            return false;
        }

        m_currentAreaIndex = destination;
        m_wasAdjacentToPlayer = false;
        SetPositionFromPlayer();
        return true;
    }

    public Vector3 GetAdjustmentFromPlayer()
    {
        Vector3 difference = transform.position - m_playerController.gameObject.transform.position;
        difference.y = 0f;

        if (difference.sqrMagnitude <= Mathf.Epsilon)
        {
            return Vector3.zero;
        }

        Vector3 forward;

        if (Mathf.Abs(difference.x) > Mathf.Abs(difference.z))
        {
            forward = difference.x > 0f
                ? Vector3.right
                : Vector3.left;
        }
        else
        {
            forward = difference.z > 0f
                ? Vector3.forward
                : Vector3.back;
        }

        Vector3 right = new Vector3(
            forward.z,
            0f,
            -forward.x
        );

        DefaultEnemy.DistanceImageData imageData = m_defaultEnemy.GetImage(m_playerController.GetCurrentIndex(), m_currentAreaIndex);
        if (imageData == null)
        {
            return Vector3.zero;
        }

        return right * imageData.Adjustment.x
             + forward * imageData.Adjustment.y;
    }
    // Playerから見た出現場所
    public void SetPositionFromPlayer()
    {
        if (m_playerController == null || m_defaultEnemy == null)
        {
            return;
        }

        //Vector2Int distance = m_playerController.GetCurrentIndex() - m_currentAreaIndex;
        Vector2Int distance = m_currentAreaIndex - m_playerController.GetCurrentIndex();

        // 位置
        transform.position = new Vector3Int(distance.y, 0, distance.x) * 10;
        transform.position += GetAdjustmentFromPlayer();
        // 回転
        Vector3 direction = m_playerController.gameObject.transform.position - transform.position;
        if (direction.sqrMagnitude > 0.000001f) transform.rotation = Quaternion.LookRotation(direction);

        DefaultEnemy.DistanceImageData imageData = m_defaultEnemy.GetImage(m_playerController.GetCurrentIndex(), m_currentAreaIndex);
        if (imageData == null)
        {
            return;
        }

        // 大きさ
        BoxCollider boxCollider = GetComponent<BoxCollider>();
        if (boxCollider != null)
        {
            boxCollider.size = new(imageData.Size.x, imageData.Size.y, 1);
        }

        // 距離別の画像・アニメーションを切り替え
        ApplyDistanceVisual(imageData);

        //Debug.Log(m_currentAreaIndex + " - " + m_playerController.GetCurrentIndex() + " = " + distance + "  のポジション");
    }

    private void ApplyDistanceVisual(DefaultEnemy.DistanceImageData imageData)
    {
        SetupVisualComponents();

        if (imageData.AnimationClip != null &&
            m_visualAnimator != null &&
            m_overrideController != null &&
            m_baseAnimationClip != null)
        {
            if (m_visualSpriteRenderer != null && imageData.Sprite != null)
            {
                m_visualSpriteRenderer.sprite = imageData.Sprite;
            }

            if (m_currentAnimationClip != imageData.AnimationClip)
            {
                m_overrideController[m_baseAnimationClip] = imageData.AnimationClip;
                m_currentAnimationClip = imageData.AnimationClip;
                m_visualAnimator.enabled = true;

                if (m_visualAnimator.isActiveAndEnabled)
                {
                    m_visualAnimator.Play(0, 0, 0f);
                    m_needsAnimRestart = false;
                }
                else
                {
                    m_needsAnimRestart = true;
                }
            }
            else if (!m_visualAnimator.enabled)
            {
                m_visualAnimator.enabled = true;
            }

            return;
        }

        // アニメーション未設定時は静止画にフォールバック
        m_currentAnimationClip = null;
        m_needsAnimRestart = false;

        if (m_visualAnimator != null)
        {
            m_visualAnimator.enabled = false;
        }

        if (m_visualSpriteRenderer != null && imageData.Sprite != null)
        {
            m_visualSpriteRenderer.sprite = imageData.Sprite;
        }
    }
    
    public void MoveEnemy_02()
    {
        if (m_playerController == null || m_enemyMove == null || m_defaultEnemy == null)
        {
            return;
        }

        Vector2Int playerIndex = m_playerController.GetCurrentIndex();

        // すでにプレイヤーと同じマスにいる場合は即座に接敵判定
        if (m_currentAreaIndex == playerIndex)
        {
            HandlePlayerContact();
            return;
        }

        int distanceToPlayerBeforeMove =
            Mathf.Abs(playerIndex.x - m_currentAreaIndex.x) +
            Mathf.Abs(playerIndex.y - m_currentAreaIndex.y);

        // 目的地が侵入不可または未設定なら再決定
        if (!CheckEnemyMovePosition(m_targetPosition))
        {
            NextPositionDecide();
        }

        /*
         * 新しい最短経路 A*
         */
        // 現在地の周囲のマスから、一番Goalまで近いマスを選ぶ
        List<Vector2Int> path = m_enemyMove.FindPath(m_currentAreaIndex, m_targetPosition);
        if (path == null || path.Count <= 1)
        {
            NextPositionDecide();
            path = m_enemyMove.FindPath(m_currentAreaIndex, m_targetPosition);
        }

        int moveSpeed = GetMoveSpeed();
        Vector2Int nextPosition = m_enemyMove.GetNextPosition(m_currentAreaIndex, path, moveSpeed);

        // ここに接敵判定
        Vector2Int diff = nextPosition - m_currentAreaIndex;
        Vector2Int direction = new(Math.Sign(diff.x), Math.Sign(diff.y));
        int distance = Mathf.Abs(diff.x) + Mathf.Abs(diff.y);
        bool isContact = false;

        // 移動途中のマスも確認
        for (int i = 1; i <= distance; i++)
        {
            Vector2Int checkPosi = m_currentAreaIndex + direction * i;

            if (checkPosi == playerIndex)
            {
                // まだ距離1に接敵しておらず、2マス以上の距離から一気に距離0へ踏み込む場合は
                // 1マス手前（距離1）で一度止めて猶予と距離1演出を見せる
                if (m_stopAtDistanceOneBeforeKill &&
                    !m_wasAdjacentToPlayer &&
                    distanceToPlayerBeforeMove >= 2 &&
                    i >= 2)
                {
                    nextPosition = m_currentAreaIndex + direction * (i - 1);
                    isContact = false;
                }
                else
                {
                    nextPosition = checkPosi;
                    isContact = true;
                }
                break;
            }

            if (checkPosi == m_targetPosition)
            {
                nextPosition = checkPosi;
                isContact = true;
                break;
            }
        }

        // 移動先を更新
        Debug.Log($"E: {m_currentAreaIndex} -> {nextPosition}");
        m_currentAreaIndex = nextPosition;

        int distanceToPlayerAfterMove =
            Mathf.Abs(playerIndex.x - m_currentAreaIndex.x) +
            Mathf.Abs(playerIndex.y - m_currentAreaIndex.y);

        // 距離1に到達したか記録（3マス以上離れたらリセット）
        if (distanceToPlayerAfterMove == 1)
        {
            m_wasAdjacentToPlayer = true;
        }
        else if (distanceToPlayerAfterMove >= 3)
        {
            m_wasAdjacentToPlayer = false;
        }

        // 接敵・目的地到達時の処理
        if (isContact)
        {
            if (playerIndex == m_currentAreaIndex)
            {
                HandlePlayerContact();
            }
            else
            {
                NextPositionDecide();
            }
        }
    }

    private void HandlePlayerContact()
    {
        if (m_playerState != null && m_playerState.GetCurrentState() != null &&
            m_playerState.GetCurrentState().GetStateName() == "HideState")
        {
            // 隠れてたら確率で殺す
            JudgeHidePlayer();
        }
        else
        {
            // 隠れてなければ殺す
            Debug.Log("kill");
            m_playerController.KillPlayer();
        }
    }

    // 移動量を取得（追跡中は設定確率で1〜2マス、徘徊中は設定された速度）
    private int GetMoveSpeed()
    {
        if (m_isChasingPlayer)
        {
            float oneStepRate = Mathf.Max(0f, m_chaseOneStepRate);
            float twoStepRate = 100 - m_chaseOneStepRate;
            float totalRate = oneStepRate + twoStepRate;

            if (totalRate <= 0f)
            {
                return m_defaultEnemy.GetSpeed();
            }

            float randomValue = UnityEngine.Random.Range(0f, totalRate);
            return randomValue < oneStepRate ? 1 : 2;
        }

        return m_defaultEnemy.GetSpeed();
    }

    // 隠れているプレイヤーが見つかるか判定する
    public void JudgeHidePlayer()
    {
        if (m_enemyStateMachine == null)
        {
            m_enemyStateMachine = GetComponent<StateMachine>();
        }

        m_checkHidePositionFlag = true;

        //確率で殺す殺さない
        int hideRate = (int)(m_playerController.GetFindRate() * 100);

        int randomValue = UnityEngine.Random.Range(0, 100);

        //心臓バクバクならす
        AudioManagerHamada.instance.Play("HeartSound");

        if (randomValue < hideRate)
        {   //殺す
            StartCoroutine(KillPlayer());
        }
        else
        {
            //殺さないならスタンドバイステートに移行
            Debug.Log("一旦待つ");
            m_enemyStateMachine.ChangeState("StandbyState_Time");
        }
    }

    public bool IsCheckingHidePosition()
    {
        return m_checkHidePositionFlag;
    }

    public void ResetHideCheckFlag()
    {
        m_checkHidePositionFlag = false;
    }


    private IEnumerator KillPlayer() 
    {
        yield return new WaitForSeconds(1.0f);
        m_playerController.KillPlayer();
    }

    // Playerが視界内にいるか判定（位置関係のみ）
    public bool IsPlayerInSight()
    {
        if (m_defaultEnemy == null || m_playerController == null || m_areaManager == null)
        {
            return false;
        }

        return m_defaultEnemy.CanChaseTarget(m_currentAreaIndex, m_playerController.GetCurrentIndex(), m_areaManager.GetMapData());
    }

    // Playerが視界にいるのか?
    public bool CheckPlayerInSight()
    {
        // すでに隠れているプレイヤーは新しく視認しない
        if (m_playerState != null && m_playerState.GetCurrentState() != null &&
            m_playerState.GetCurrentState().GetStateName() == "HideState")
        {
            return false;
        }

        // 見えない
        if (!IsPlayerInSight())
        {
            //ここ仮 GetComponent<EnemyView>().Hide();
            return false;
        }

        // Areaが行動可能か 未定
        if (CheckEnemyMovePosition(m_playerController.GetCurrentIndex()))
        {

        }
        m_targetPosition = m_playerController.GetCurrentIndex();
        m_isChasingPlayer = true;

        return true;
    }
    // posiが侵入可能か否か
    private bool CheckEnemyMovePosition(Vector2Int posi)
    {
        if (m_areaManager == null || m_defaultEnemy == null)
        {
            return false;
        }

        MapData mapData = m_areaManager.GetMapData();
        if (mapData == null)
        {
            return false;
        }

        AreaController targetArea = mapData.GetArea(posi);
        if (targetArea == null || targetArea.GetAreaType() == AREA_TYPE.WALL)
        {
            return false;
        }

        foreach (AreaController area in m_defaultEnemy.GetNoAreaData())
        {
            if (area == targetArea)
            {
                return false;
            }
        }

        return true;
    }
    // 位置決め
    public void NextPositionDecide()
    {
        // Playerを視認するか?
        bool playerInSight = CheckPlayerInSight();
        Debug.Log("視認: " + playerInSight);

        // 見える      追う
        if (playerInSight)
        {
            // CheckPlayerInSight()内に書いてある。
        }
        // 見えない    ランダム座標へ
        else
        {
            m_isChasingPlayer = false;
            if (m_areaManager == null || m_areaManager.GetMapData() == null)
            {
                return;
            }

            MapData mapData = m_areaManager.GetMapData();
            List<Vector2Int> passableCandidates = new List<Vector2Int>();
            List<Vector2Int> fallbackCandidates = new List<Vector2Int>();

            for (int y = 0; y < mapData.GetHeight(); y++)
            {
                for (int x = 0; x < mapData.GetWidth(); x++)
                {
                    Vector2Int pos = new Vector2Int(x, y);
                    if (pos == m_currentAreaIndex || !CheckEnemyMovePosition(pos))
                    {
                        continue;
                    }

                    AreaController area = mapData.GetArea(pos);
                    if (area != null && area.GetAreaType() == AREA_TYPE.PASSABLE)
                    {
                        passableCandidates.Add(pos);
                    }
                    else
                    {
                        fallbackCandidates.Add(pos);
                    }
                }
            }

            List<Vector2Int> candidates = passableCandidates.Count > 0 ? passableCandidates : fallbackCandidates;
            if (candidates.Count > 0)
            {
                m_targetPosition = candidates[UnityEngine.Random.Range(0, candidates.Count)];
                Debug.Log("NextPosi: " + m_targetPosition);
            }
        }
    }

    public Vector2Int GetCurrentAreaIndex()
    {
        return m_currentAreaIndex;
    }
}
