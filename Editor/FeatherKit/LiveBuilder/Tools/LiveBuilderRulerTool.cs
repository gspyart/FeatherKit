using System.Collections.Generic;
using UnityEditor.ShortcutManagement;
using UnityEngine;
using static FeatherKit.EditorTools.LiveBuilder.LiveBuilderIconRasterizer;

namespace FeatherKit.EditorTools.LiveBuilder
{
    /// <summary>
    /// «Линейка»: клик — начало, клик — конец, и в сцене встаёт линейка-объект с расстоянием (<see cref="LiveBuilderRuler"/>).
    /// Построек не создаёт и не правит; контур выделенного при ней не виден.
    /// </summary>
    public sealed class LiveBuilderRulerTool : LiveBuilderTool
    {
        private readonly LiveBuilderRuler ruler = new();


        // ── Описание ─────────────────────────────────────────────────────

        public override string Id => "Ruler";

        public override string DisplayName => "Ruler";

        public override string Tooltip => "Клик — начало, клик — конец: в сцене встаёт линейка с расстоянием";

        public override int PaletteOrder => 7;

        // Линейка наискось с делениями.
        public override List<Vector2[]> IconLines
        {
            get
            {
                var lines = new List<Vector2[]> { Points(3, 16, 16, 3, 21, 8, 8, 21, 3, 16) };
                var edgeStart = new Vector2(3, 16);
                var edgeEnd = new Vector2(16, 3);
                var inward = new Vector2(1f, 1f).normalized;

                for (var tick = 1; tick <= 5; tick++)
                {
                    var point = Vector2.Lerp(edgeStart, edgeEnd, tick / 6f);
                    lines.Add(new[] { point, point + inward * (tick % 2 == 0 ? 3.5f : 2f) });
                }

                return lines;
            }
        }


        // ── Что правит ───────────────────────────────────────────────────

        public override bool ShowsContour => false;


        // ── Окно сцены ───────────────────────────────────────────────────

        public override bool IsBusy => ruler.IsActive;

        public override LiveBuilderDrawingReport DrawingReport => ruler.Report();

        public override string Hint => ruler.Hint;

        public override string[] KeyHints { get; } = { "Click, click — a ruler object with the distance stays in the scene", "Points snap to corners, midpoints and edges" };


        // ── Клавиша ──────────────────────────────────────────────────────

        [Shortcut(LiveBuilderShortcutIds.ToolsPrefix + "Ruler", typeof(LiveBuilderIdleShortcutContext), KeyCode.Alpha8)]
        private static void SelectByShortcut()
        {
            LiveBuilderToolPalette.SelectToolOrNextMode<LiveBuilderRulerTool>();
        }


        [Shortcut(LiveBuilderShortcutIds.ToolsPrefix + "Ruler" + LiveBuilderShortcutIds.PreviousModeSuffix, typeof(LiveBuilderIdleShortcutContext),
            KeyCode.Alpha8, ShortcutModifiers.Shift)]
        private static void SelectPreviousModeByShortcut()
        {
            LiveBuilderToolPalette.SelectToolOrPreviousMode<LiveBuilderRulerTool>();
        }


        // ── Что правит: проверка ─────────────────────────────────────────

        // Ничего не правит.
        protected override bool CanEditTarget(Component target)
        {
            return false;
        }


        // ── Окно сцены: мышь ─────────────────────────────────────────────

        // Конец линейки следит за мышью.
        public override bool OnMouseMove(Ray worldRay, Event current)
        {
            ruler.UpdateHover(worldRay);
            return true;
        }


        // Клик — начало линейки, следующий — конец.
        public override bool OnMouseDown(Ray worldRay, Event current)
        {
            ruler.Click(worldRay);
            return true;
        }


        // ── Окно сцены: отмена и вид ─────────────────────────────────────

        // Бросить начатый замер.
        public override void Cancel()
        {
            ruler.Cancel();
        }


        // Линия замера и расстояние.
        public override void DrawPreview()
        {
            ruler.DrawPreview();
        }
    }
}
