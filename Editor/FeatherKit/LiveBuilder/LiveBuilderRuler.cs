using FeatherKit.LevelDesign;
using UnityEditor;
using UnityEngine;

namespace FeatherKit.EditorTools.LiveBuilder
{
    /// <summary>
    /// Жест инструмента «Линейка»: клик — начало, клик — конец, и там встаёт линейка-объект (<see cref="LevelRuler"/>, ставит <see cref="LevelRulerCreator"/>).
    /// Пока конец не поставлен — отрезок до мыши и расстояние по горизонтали и по высоте.
    /// Точки — на поверхностях под мышью, по сетке; в пустоте — на полу этажа. Esc — бросить начатую.
    /// </summary>
    public sealed class LiveBuilderRuler
    {
        // Концы ближе — это двойной клик в одну точку, а не линейка, м.
        private const float MinRulerLength = 0.001f;

        private static readonly Color PreviewColor = Color.white;

        private Vector3? start;
        private Vector3? hovered;


        public bool IsActive => start != null;

        public string Hint => start == null
            ? "Click — where the ruler starts"
            : "Click — where the ruler ends " + LiveBuilderHintKeys.Esc + " cancel";


        // ── Мышь ─────────────────────────────────────────────────────────

        public void UpdateHover(Ray worldRay)
        {
            hovered = TryGetPoint(worldRay, out var point) ? point : null;
        }


        // Второй клик ставит линейку и выделяет её: в инспекторе — замер, Delete — убрать.
        public void Click(Ray worldRay)
        {
            if (!TryGetPoint(worldRay, out var point))
                return;

            if (start is not { } from)
            {
                start = point;
                return;
            }

            if (Vector3.Distance(from, point) < MinRulerLength)
                return;

            var ruler = LevelRulerCreator.CreateRuler(from, point);
            Selection.activeGameObject = ruler.gameObject;
            start = null;
        }


        public void Cancel()
        {
            start = null;
        }


        // Расстояние, по горизонтали и по высоте для секции Drawing (<see cref="LiveBuilderDrawingReport"/>). Не меряешь — null.
        public LiveBuilderDrawingReport Report()
        {
            if (start is not { } from)
                return null;

            var report = new LiveBuilderDrawingReport("Ruler", 1, 2, "To");

            if (hovered is { } to)
                report.WithSize("Distance", Vector3.Distance(from, to))
                    .WithSize("Horizontal", new Vector2(to.x - from.x, to.z - from.z).magnitude)
                    .WithSize("Height", to.y - from.y);

            return report.WithKeys(null, "cancel");
        }


        // Точка под мышью: на объекте из коробок или любой видимой геометрии, а в пустоте — на полу этажа. По сетке мира.
        private static bool TryGetPoint(Ray worldRay, out Vector3 point)
        {
            if (BoxModelPicker.TryPickSurface(worldRay, out var surfaceHit))
            {
                point = LiveBuilderGrid.Snap(surfaceHit.Model.transform.TransformPoint(surfaceHit.LocalPoint));
                return true;
            }

            if (BoxModelPicker.TryRaycastVisible(worldRay, float.MaxValue, out var hit))
            {
                point = LiveBuilderGrid.Snap(hit.point);
                return true;
            }

            var floor = BoxModelDrawPlaneFinder.StoreyFloorPlane(null);

            if (floor.TryIntersect(worldRay, out point))
            {
                point = floor.SnapOnPlane(point);
                return true;
            }

            return false;
        }


        // ── Рамка ────────────────────────────────────────────────────────

        // Отрезок до мыши, катеты по горизонтали и высоте, надпись с расстоянием.
        public void DrawPreview()
        {
            var from = start ?? hovered;
            var to = start != null ? hovered : null;

            if (from is not { } a)
                return;

            Handles.color = PreviewColor;
            Handles.DrawWireDisc(a, Vector3.up, HandleUtility.GetHandleSize(a) * 0.06f);

            if (to is not { } b)
                return;

            var horizontal = new Vector2(b.x - a.x, b.z - a.z).magnitude;
            var rise = b.y - a.y;

            var corner = new Vector3(b.x, a.y, b.z);
            Handles.color = new Color(PreviewColor.r, PreviewColor.g, PreviewColor.b, 0.5f);
            Handles.DrawDottedLine(a, corner, 4f);
            Handles.DrawDottedLine(corner, b, 4f);
            Handles.color = PreviewColor;
            Handles.DrawLine(a, b, 3f);
            Handles.DrawWireDisc(b, Vector3.up, HandleUtility.GetHandleSize(b) * 0.06f);

            var text = LiveBuilderSceneText.FormatMeters(Vector3.Distance(a, b)) + " m — across " + LiveBuilderSceneText.FormatMeters(horizontal) +
                       " m, up " + (rise < 0f ? "−" : "+") + LiveBuilderSceneText.FormatMeters(rise) + " m";
            LiveBuilderSceneText.DrawLabel((a + b) / 2f, text);
        }
    }
}
