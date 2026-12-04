using System.Globalization;
using FeatherKit.LevelDesign;
using UnityEditor;
using UnityEngine;

namespace FeatherKit.EditorTools
{
    /// <summary>
    /// Линейка на уровне в редакторе: отрезок с длиной в окне сцены, у выделенной — ручки концов и замер в инспекторе.
    /// Концы на разной высоте — ещё пунктир вбок и вверх со своими длинами.
    /// Отдельно от <see cref="LevelRuler"/>, чтобы код редактора не попал в игру.
    /// </summary>
    [CanEditMultipleObjects]
    [CustomEditor(typeof(LevelRuler))]
    public class LevelRulerEditor : FDescriptionInspector
    {
        private const string MoveEndUndoName = "Move Level Ruler End";

        private const float LineThickness = 3f;
        private const float DottedLineSpacing = 4f;

        // Размер точки на конце — доля от размера ручки: на экране она одинаковая вблизи и вдали.
        private const float EndDotSize = 0.08f;

        // Катет короче — не рисуем: линейка почти ровная, пунктир лёг бы на неё, м.
        private const float MinLegLength = 0.01f;

        // Подпись длины — над серединой отрезка, пикс.: не под ручкой переноса объекта.
        private const float LengthLabelLift = 14f;

        private static readonly Color RulerColor = new(1f, 0.8f, 0.2f);
        private static readonly Color LegColor = new(1f, 0.8f, 0.2f, 0.6f);
        private static readonly Color LabelBackgroundColor = new(0.1f, 0.1f, 0.1f, 0.85f);

        private static GUIStyle labelStyle;


        private static GUIStyle LabelStyle => labelStyle ??= new GUIStyle(EditorStyles.boldLabel)
        {
            alignment = TextAnchor.MiddleCenter,
            padding = new RectOffset(6, 6, 2, 2),
            normal = { textColor = Color.white }
        };


        // ── Окно сцены ───────────────────────────────────────────────────

        [DrawGizmo(GizmoType.Selected | GizmoType.NonSelected | GizmoType.Pickable)]
        private static void DrawRuler(LevelRuler ruler, GizmoType gizmoType)
        {
            var startPoint = ruler.StartPoint;
            var endPoint = ruler.EndPoint;

            // Линия и точки Gizmos — чтобы линейку выделял клик; толстая линия Handles — чтобы её было видно.
            Gizmos.color = RulerColor;
            Gizmos.DrawLine(startPoint, endPoint);
            Gizmos.DrawSphere(startPoint, HandleUtility.GetHandleSize(startPoint) * EndDotSize);
            Gizmos.DrawSphere(endPoint, HandleUtility.GetHandleSize(endPoint) * EndDotSize);

            Handles.color = RulerColor;
            Handles.DrawLine(startPoint, endPoint, LineThickness);

            DrawLegs(ruler, startPoint, endPoint);
            DrawLabel((startPoint + endPoint) / 2f, FormatMeters(ruler.Length) + " m", LengthLabelLift);
        }

        // Пунктир вбок по высоте начала и вверх до конца — только у косой линейки.
        private static void DrawLegs(LevelRuler ruler, Vector3 startPoint, Vector3 endPoint)
        {
            var horizontalLength = ruler.HorizontalLength;
            var heightDifference = ruler.HeightDifference;

            if (horizontalLength < MinLegLength || Mathf.Abs(heightDifference) < MinLegLength)
                return;

            var corner = new Vector3(endPoint.x, startPoint.y, endPoint.z);

            Handles.color = LegColor;
            Handles.DrawDottedLine(startPoint, corner, DottedLineSpacing);
            Handles.DrawDottedLine(corner, endPoint, DottedLineSpacing);

            DrawLabel((startPoint + corner) / 2f, FormatMeters(horizontalLength) + " m", 0f);
            DrawLabel((corner + endPoint) / 2f, FormatSignedMeters(heightDifference) + " m", 0f);
        }

        // Надпись на тёмной подложке, одного размера на экране: замер должен читаться и издалека.
        private static void DrawLabel(Vector3 worldPoint, string text, float liftInPixels)
        {
            if (Event.current == null || Event.current.type != EventType.Repaint)
                return;

            var guiPoint = HandleUtility.WorldToGUIPointWithDepth(worldPoint);

            if (guiPoint.z < 0f)
                return;

            var content = new GUIContent(text);
            var size = LabelStyle.CalcSize(content);
            var rect = new Rect(guiPoint.x - size.x / 2f, guiPoint.y - size.y / 2f - liftInPixels, size.x, size.y);

            Handles.BeginGUI();
            EditorGUI.DrawRect(rect, LabelBackgroundColor);
            GUI.Label(rect, content, LabelStyle);
            Handles.EndGUI();
        }


        // ── Инспектор ────────────────────────────────────────────────────

        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();

            if (targets.Length != 1)
                return;

            var ruler = (LevelRuler)target;

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Length", FormatMeters(ruler.Length) + " m");
            EditorGUILayout.LabelField("Horizontal", FormatMeters(ruler.HorizontalLength) + " m");
            EditorGUILayout.LabelField("Height", FormatSignedMeters(ruler.HeightDifference) + " m");
        }


        // ── Числа ────────────────────────────────────────────────────────

        private static string FormatMeters(float meters)
        {
            return Mathf.Abs(meters).ToString("0.##", CultureInfo.InvariantCulture);
        }

        private static string FormatSignedMeters(float meters)
        {
            return (meters < 0f ? "−" : "+") + FormatMeters(meters);
        }


        // ── Unity-события ────────────────────────────────────────────────

        // Ручки концов у выделенной линейки; по осям объекта, если в Unity выбран поворот Local.
        // Сцену с выделенной линейкой закрыли — инспектор ещё не пересобран, а линейки уже нет.
        private void OnSceneGUI()
        {
            var ruler = target as LevelRuler;

            if (ruler == null)
                return;

            var handleRotation = Tools.pivotRotation == PivotRotation.Local ? ruler.transform.rotation : Quaternion.identity;

            var startPoint = ruler.StartPoint;
            var endPoint = ruler.EndPoint;

            EditorGUI.BeginChangeCheck();
            var movedStartPoint = Handles.PositionHandle(startPoint, handleRotation);
            var movedEndPoint = Handles.PositionHandle(endPoint, handleRotation);

            if (!EditorGUI.EndChangeCheck())
                return;

            Undo.RecordObject(ruler, MoveEndUndoName);

            if (movedStartPoint != startPoint)
                ruler.StartPoint = movedStartPoint;

            if (movedEndPoint != endPoint)
                ruler.EndPoint = movedEndPoint;
        }
    }
}
