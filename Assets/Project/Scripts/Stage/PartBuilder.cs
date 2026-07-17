using UnityEngine;
using EditorAttributes;


#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif
public class PartBuilder : MonoBehaviour
{
    [Line(lineThickness: 1f)]
    [SerializeField, ShowField(nameof(_isPrefab)), Rename("ガイド表示")] bool _showGizmos = true;
    [SerializeField, ConditionalField(ConditionType.AND, ConditionResult.ShowHide, nameof(_showGizmos), nameof(_isPrefab)), IndentProperty(30f), Rename("道範囲を表示")] bool _showRoadArea = true;
    [SerializeField, ConditionalField(ConditionType.AND, ConditionResult.ShowHide, nameof(_showGizmos), nameof(_isPrefab)), IndentProperty(30f), Rename("パーツ設置範囲を表示")] bool _showPartArea = true;
    [SerializeField, MessageBox("Prefab編集モードのみで表示可能です。", nameof(_isEditor), MessageMode.Warning)] Void _EditorGuiElement_MessageInEditModeHolder;
    [SerializeField, MessageBox("パーツ設置範囲の底面の水色が設置するオブジェクトを貫通するようにしてください\nこのオブジェクトのX, Yスケールを変更するとGizmoの表示範囲が変わります。", nameof(_isPrefab), MessageMode.Log)] Void _editorGuiElement_MessageInPrefabModeHolder;
    bool _sRA = true;
    bool _sPA = true;
    bool _stateRestored = false;
    private bool _isPrefab = false;
    private bool _isEditor = false;
    void OnDrawGizmos()
    {
#if UNITY_EDITOR
        // 1. 現在のPrefabステージを取得
        var stage = PrefabStageUtility.GetCurrentPrefabStage();

        // 2. nullでなければ「Prefab編集モード中」であると判定
        if (stage == null)
        {
            _isPrefab = false;
            _isEditor = true;
            return;
        }
#endif
        _isPrefab = true;
        _isEditor = false;
        transform.position = new Vector3(transform.localScale.x * -.5f, transform.localScale.y * .5f, 0f);
        if (transform.localScale.z != 40) transform.localScale = new Vector3(transform.localScale.x, transform.localScale.y, 40);
        Matrix4x4 originMat = Gizmos.matrix;
        if (_showGizmos)
        {
            if (!_stateRestored)
            {
                _showRoadArea = _sRA;
                _showPartArea = _sPA;
                _stateRestored = true;
            }
        }
        else
        {
            if (_stateRestored)
            {
                _stateRestored = false;
                _sRA = _showRoadArea;
                _sPA = _showPartArea;
                _showRoadArea = false;
                _showPartArea = false;
            }
        }
        if (_showPartArea)
        {
            Gizmos.color = Color.gray * new Color(1f, 1f, 1f, .3f);
            Gizmos.DrawWireCube(transform.position, transform.localScale);
            Gizmos.matrix = transform.localToWorldMatrix;
            // for (float i = -.5f; i <= .5f; i += .02f)
            // {
            // Gizmos.DrawLine(new Vector3(-0.5f, -0.5f, i), new Vector3(i, -0.5f, -0.5f));
            // Gizmos.DrawLine(new Vector3(i, -0.5f, 0.5f), new Vector3(0.5f, -0.5f, i));

            // Gizmos.DrawLine(new Vector3(0.5f, -0.5f, -i), new Vector3(i, -0.5f, -0.5f));
            // Gizmos.DrawLine(new Vector3(-0.5f, -0.5f, i), new Vector3(-i, -0.5f, 0.5f));

            // }
            Gizmos.color = (Color.cyan + Color.red * new Color(.3f, 1, 1, 1f)) * new Color(1, 1, 1, .3f);
            Gizmos.DrawCube(new Vector3(0, -.5f, 0), new Vector3(1, 0, 1));

        }
        if (_showRoadArea)
        {
            Gizmos.matrix = originMat;
            Gizmos.color = Color.green * new Color(1f, 1f, 1f, .3f);
            Gizmos.DrawCube(Vector3.up * transform.position.y, new Vector3(16.622f, transform.localScale.y, transform.localScale.z));

        }
    }
}
