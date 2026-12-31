using NUnit.Framework;
using Unity.VisualScripting;
using UnityEngine;
using static PlayerController;
using System.Collections.Generic;

/*
 * プレイヤーを視認していない場合
 * 数秒間前を見る
 */
[CreateAssetMenu(fileName = "newStandbyState_Time", menuName = "States/EnemyStates/StandbyState_Time")]
public class StandbyState_Time : EnemyStateBase
{
    [SerializeField] float m_time;
    float m_timer;

    EnemyManager m_enemyManager;
    EnemyObject  m_object;

    public override void Awake()
    {
        m_stateName = "StandbyState_Time";
    }

    public override void Start()
    {
        m_timer = 0.0f;
        m_enemyManager = m_stateOwner.GetComponent<EnemyController>().GetEnemyManager();
        m_object = m_stateOwner.GetComponent<EnemyObject>();
    }

    public override void EnterState()
    {
        m_timer = 0.0f;
        if (m_enemyManager == null)
        {
            m_enemyManager = m_stateOwner.GetComponent<EnemyController>().GetEnemyManager();
        }
        if (m_object == null)
        {
            m_object = m_stateOwner.GetComponent<EnemyObject>();
        }
        Debug.Log(m_enemyManager);
    }

    public override void UpdateState()
    {
        m_timer += Time.deltaTime;

        if (m_time <= m_timer)
        {
            m_enemyManager.GetPlayerController().ExitHideState();

            m_enemyManager.GetPlayerController().IncreaseHideRate();

            m_enemyManager.GetPlayerController().SetHideSpot(null);

            AudioManagerHamada.instance.Stop("HeartSound");

            //別のエリアに移動
            DecideWarpPoint();

            // 次の行先を決める
            m_object.NextPositionDecide();

            // state切り替え
            m_stateOwner.GetComponent<StateMachine>().ChangeState("WanderState");

            m_timer = 0.0f;
        }
    }

    public override void ExitState()
    {
        if (m_object != null)
        {
            m_object.ResetHideCheckFlag();
        }
    }

    public override void InitEnemyState(GameObject enemyObject)
    {
        m_enemyObject = enemyObject;
        if (m_enemyObject != null)
        {
            EnemyController enemyController = m_enemyObject.GetComponent<EnemyController>();
            if (enemyController != null)
            {
                m_enemyManager = enemyController.GetEnemyManager();
            }
            m_object = m_enemyObject.GetComponent<EnemyObject>();
        }
        Debug.Log(m_enemyManager);
    }

    private void DecideWarpPoint() 
    {
        Vector2 playerIndex = m_enemyManager.GetPlayerController().GetCurrentIndex();

        List<AreaController> list = m_stateOwner.GetComponent<EnemyController>().GetWarpPointList();

        Vector2Int warpPoint = m_stateOwner.GetComponent<EnemyObject>().GetCurrentAreaIndex();

        float maxDistance = -1f;

        foreach (AreaController area in list)
        {
            if (area == null) continue;

            Vector2Int areaPos = area.GetAreaPosition();
            // マンハッタン距離（グリッド上の歩数）
            float distance = Mathf.Abs(areaPos.x - playerIndex.x) + Mathf.Abs(areaPos.y - playerIndex.y);

            if (maxDistance < distance)
            {
                maxDistance = distance;
                warpPoint = areaPos;
            }
        }

        //実際に移動
        m_object.Teleport(warpPoint.x, warpPoint.y);
    }

    public override void AutoMove()
    {

    }
}
