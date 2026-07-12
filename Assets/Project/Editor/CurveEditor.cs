using UnityEditor;
using UnityEngine;

public class CurveEditor : EditorWindow
{
    private ICurceEditable target;
    private Object targetObject;

    [MenuItem("Window/Custom Curve Editor")]
    public static void Showwindow()
    {
        GetWindow<CurveEditor>("カーブエディタ");
    }

    private void OnSelectionChange()
    {
        UpdateTarget();
    }

    private void OnEnable()
    {
        UpdateTarget();
    }

    private void UpdateTarget()
    {
        if (Selection.activeGameObject != null)
        {
            var editable = Selection.activeGameObject.GetComponent<ICurceEditable>();

            if (editable != null)
            {
                target = editable;
                targetObject = editable as Object;
                Repaint();
                return;
            }
        }

        target = null;
        targetObject = null;
    }

    private void OnGUI()
    {
        if (target == null || targetObject == null)
        {
            EditorGUILayout.HelpBox("ICurveEditable を実装したオブジェクトを選択してください", MessageType.Info);
            return;
        }

        EditorGUILayout.LabelField($"編集中のオブジェクト：{targetObject.name}", EditorStyles.boldLabel);
        EditorGUILayout.Space();

        // データの取得
        float minLimitX = target.minLimitX;
        float maxLimitX = target.maxLimitX;
        float minLimitY = target.minLimitY;
        float maxLimitY = target.maxLimitY;
        AnimationCurve curve = target.curve;

        // カーブを描画する領域を確保
        Rect curveRect = EditorGUILayout.GetControlRect(false, 200);

        // 背景の描画
        EditorGUI.DrawRect(curveRect, new Color(0.15f, 0.15f, 0.15f, 1.0f));

        // 外枠の線を引く
        Color lineColor = new Color(1.0f, 0.8f, 0.0f, 0.8f);
        EditorGUI.DrawRect(new Rect(curveRect.x, curveRect.y, curveRect.width, 1.5f), lineColor);
        EditorGUI.DrawRect(new Rect(curveRect.x, curveRect.yMax, curveRect.width, 1.5f), lineColor);
        EditorGUI.DrawRect(new Rect(curveRect.x, curveRect.y, 1.5f, curveRect.height), lineColor);
        EditorGUI.DrawRect(new Rect(curveRect.x, curveRect.y, 1.5f, curveRect.height), lineColor);

        // カーブの描画
        float totalRangeX = maxLimitX - minLimitX;
        float totalRangeY = maxLimitY - minLimitY;
        if (totalRangeX <= 0.0f) totalRangeX = 1.0f;
        if (totalRangeY <= 0.0f) totalRangeY = 1.0f;

        Rect curveRanges = new Rect(minLimitX, minLimitY, totalRangeX, totalRangeY);

        EditorGUI.BeginChangeCheck();
        curve = EditorGUI.CurveField(curveRect, curve, Color.green, curveRanges);

        if (EditorGUI.EndChangeCheck())
        {
            Object owner = target.curveOwner != null ? target.curveOwner : targetObject;
            Undo.RecordObject(owner, "Modify Curve Data");
            target.curve = curve;
            EditorUtility.SetDirty(owner);
        }
    }
}
