using UnityEngine;
using EditorAttributes;


#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif
public class PartBuilder : MonoBehaviour
{
    [Line(lineThickness: 1f)]
    [SerializeField, ShowField(nameof(isPrefab))] bool showGizmos = true;
    [SerializeField, ConditionalField(ConditionType.AND, ConditionResult.ShowHide, nameof(showGizmos), nameof(isPrefab)), IndentProperty(30f)] bool showRoadArea = true;
    bool sRA = true;
    [SerializeField, ConditionalField(ConditionType.AND, ConditionResult.ShowHide, nameof(showGizmos), nameof(isPrefab)), IndentProperty(30f)] bool showPartArea = true;
    [SerializeField, MessageBox("Prefab編集モードのみで表示可能です。", nameof(isEditor), MessageMode.Warning)] Void ___messageInEditModeHolder;
    bool sPA = true;
    bool stateRestored = false;
    private bool isPrefab = false;
    private bool isEditor = false;
    void OnDrawGizmos()
    {
#if UNITY_EDITOR
        // 1. 現在のPrefabステージを取得
        var stage = PrefabStageUtility.GetCurrentPrefabStage();

        // 2. nullでなければ「Prefab編集モード中」であると判定
        if (stage == null)
        {
            isPrefab = false;
            isEditor = true;
            return;
        }
#endif
        isPrefab = true;
        isEditor = false;
        if (showGizmos)
        {
            if (!stateRestored)
            {
                showRoadArea = sRA;
                showPartArea = sPA;
                stateRestored = true;
            }
        }
        else
        {
            if (stateRestored)
            {
                stateRestored = false;
                sRA = showRoadArea;
                sPA = showPartArea;
                showRoadArea = false;
                showPartArea = false;
            }
        }
        if (showPartArea)
        {
            Gizmos.color = Color.gray * new Color(1f, 1f, 1f, .3f);
            Gizmos.DrawWireCube(transform.position, transform.localScale);
            Gizmos.matrix = transform.localToWorldMatrix;
            for (float i = -.5f; i <= .5f; i += .02f)
            {
                Gizmos.DrawLine(new Vector3(-0.5f, -0.5f, i), new Vector3(i, -0.5f, -0.5f));
                Gizmos.DrawLine(new Vector3(i, -0.5f, 0.5f), new Vector3(0.5f, -0.5f, i));

                Gizmos.DrawLine(new Vector3(0.5f, -0.5f, -i), new Vector3(i, -0.5f, -0.5f));
                Gizmos.DrawLine(new Vector3(-0.5f, -0.5f, i), new Vector3(-i, -0.5f, 0.5f));

            }

        }
        if (showRoadArea)
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = Color.green * new Color(1f, 1f, 1f, .3f);
            Gizmos.DrawCube(Vector3.right * 0.459f, new Vector3(0.365f, 1f, 2f));

        }
    }
}
