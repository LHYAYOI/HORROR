using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class EnemyManager : MonoBehaviour
{
    [Header("Player")]
    [SerializeField] PlayerController m_playerController;
    [SerializeField] StateMachine m_playerState;
    Vector2Int m_lastPlayerPosition;

    [Header("Enemy")]
    [SerializeField] GameObject m_enemyPrefab;
    [SerializeField] GameObject m_enemyParent;
    [SerializeField] List<DefaultEnemy> m_spawnEnemyList;
    [SerializeField] List<GameObject> m_spawnedEnemyList = new();

    [Header("Area")]
    [SerializeField] AreaManager m_areaManager;

    GameObject m_enemyObject;

    private void Update()
    {
        if (Keyboard.current.eKey.wasPressedThisFrame)
        {
            FarstEncount();
            //SetView(true);
        }
    }

    public void AutoMove()
    {
        // 自動
        foreach (GameObject enemy in m_spawnedEnemyList)
        {
            //enemy.GetComponent<EnemyObject>().AutoMove();
            EnemyStateBase currentState = (EnemyStateBase)enemy.GetComponent<StateMachine>().GetCurrentState();
            currentState.AutoMove();
            enemy.GetComponent<EnemyObject>().SetPositionFromPlayer();
        }

        SetView();
    }

    // プレイヤーが隠れた時の処理
    public void OnPlayerHide()
    {
        foreach (GameObject enemy in m_spawnedEnemyList)
        {
            EnemyObject enemyObject = enemy.GetComponent<EnemyObject>();

            // Enemyに見つかった状態で隠れた場合、確率判定または数秒待機に入る
            if (enemyObject.IsPlayerInSight())
            {
                enemyObject.JudgeHidePlayer();
                enemyObject.SetPositionFromPlayer();
                continue;
            }

            // 見つかっていない状態で隠れた場合は通常通り移動
            EnemyStateBase currentState = (EnemyStateBase)enemy.GetComponent<StateMachine>().GetCurrentState();
            currentState.AutoMove();
            enemyObject.SetPositionFromPlayer();
        }

        SetView();
    }

    // いずれかのEnemyが隠れ場所を確認中か
    public bool IsCheckingHidePlayer()
    {
        foreach (GameObject enemy in m_spawnedEnemyList)
        {
            EnemyObject enemyObject = enemy.GetComponent<EnemyObject>();
            if (enemyObject != null && enemyObject.IsCheckingHidePosition())
            {
                return true;
            }
        }

        return false;
    }

    // 始めて怪異と触れた時
    public void FarstEncount()
    {
        // スポーン
        foreach (DefaultEnemy enemy in m_spawnEnemyList)
        {
            // prefabからInstantiate
            GameObject instantEnemy = Instantiate(m_enemyPrefab);

            instantEnemy.transform.SetParent(m_enemyParent.transform);

            // 初期化
            instantEnemy.GetComponent<EnemyObject>().Init(enemy);
            StateMachine stateMachine = instantEnemy.GetComponent<StateMachine>();
            foreach (EnemyStateBase state in enemy.GetStateList())
            {
                state.InitEnemyState(instantEnemy);
                stateMachine.AddState(state);
            }
            stateMachine.ChangeState(0);

            // 追加
            m_spawnedEnemyList.Add(instantEnemy);
        }

        m_enemyObject = m_spawnedEnemyList[0];

        SetView();
    }

    // 可視 不可視
    public void SetView()
    {
        foreach (GameObject enemy in m_spawnedEnemyList)
        {
            EnemyObject enemyObject = enemy.GetComponent<EnemyObject>();
            enemyObject.SetPositionFromPlayer();

            // プレイヤーから直線だったら
            if (enemyObject.CheckPlayerInSight())
            {
                enemy.GetComponent<EnemyController>().ViewSet();
            }
            else
            {
                enemy.GetComponent<EnemyController>().ViewSet(false);
            }
        }
    }

    public void SetView(bool viewFlag)
    {
        foreach (GameObject enemy in m_spawnedEnemyList)
        {
            enemy.GetComponent<EnemyController>().ViewSet(viewFlag);
        }
    }

    public PlayerController GetPlayerController()
    {
        return m_playerController;
    }

    public GameObject GetEnemyObject()
    {
        return m_enemyObject;
    }
}
