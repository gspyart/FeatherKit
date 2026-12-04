using UnityEngine;
using UnityEngine.UIElements;

namespace FeatherKit.EditorTools
{
    /// <summary>
    /// Не рисовать то, чего не видно или некогда разглядеть, — часть ScenarioGraphView. Касается стопок блоков (IMGUI):
    /// - за краем холста и при сильном отдалении — не рисуются
    /// - пока холст зумят — тоже; при сдвиге — только если видимых стопок больше бюджета. Появляются, когда холст замер
    /// - видимость пересчитывается, когда двигают холст и когда нода сдвинулась или сменила размер
    /// Каждая IMGUI-стопка стоит ~0.65 мс на перерисовку окна. Размер нод не меняется — провода на месте.
    /// </summary>
    internal class ScenarioCanvasDetailCulling
    {
        /// <summary>Мельче этого масштаба поля блоков не прочесть — видны шапки, сводки и провода.</summary>
        public const float DetailScale = 0.35f;

        /// <summary>Столько видимых стопок холст ещё тянет перерисовывать каждый кадр сдвига: ~20 мс на кадр.</summary>
        public const int StacksShownWhilePanning = 30;

        private const long SettleMilliseconds = 150;

        private readonly ScenarioGraphView graphView;
        private readonly IVisualElementScheduledItem settle;
        private readonly IVisualElementScheduledItem refreshAfterLayout;
        private float lastScale;
        private int shownStackCount;
        private bool isHiddenForMotion;


        public ScenarioCanvasDetailCulling(ScenarioGraphView graphView)
        {
            this.graphView = graphView;
            lastScale = graphView.viewTransform.scale.x;

            settle = graphView.schedule.Execute(ShowAfterMotion);
            settle.Pause();

            refreshAfterLayout = graphView.schedule.Execute(Refresh);
            refreshAfterLayout.Pause();

            graphView.viewTransformChanged += _ => HandleViewMoved();
            graphView.RegisterCallback<GeometryChangedEvent>(_ => Refresh());
            graphView.Rebuilt += WatchElements;
        }


        public void Refresh()
        {
            var showsDetails = !isHiddenForMotion && graphView.viewTransform.scale.x >= DetailScale;
            var visibleArea = graphView.worldBound;
            var shownCount = 0;

            graphView.contentViewContainer.Query<IMGUIContainer>().ForEach(container =>
            {
                container.visible = showsDetails && Overlaps(container.worldBound, visibleArea);

                if (container.visible)
                    shownCount++;
            });

            // Пока стопки спрятаны на время движения, помним, сколько их было: по этому числу решаем, прятать ли дальше.
            if (!isHiddenForMotion)
                shownStackCount = shownCount;
        }

        // До первой раскладки размеров нет (ширина — NaN) — такую стопку лучше нарисовать, чем потерять.
        private static bool Overlaps(Rect area, Rect visibleArea)
        {
            var hasSizes = area.width > 0f && visibleArea.width > 0f && !float.IsNaN(area.x);

            return !hasSizes || area.Overlaps(visibleArea);
        }


        // ── Движение холста ──────────────────────────────────────────────

        // Инерция тачпада шлёт сдвиги ещё секунду-две: прячет и откладывает показ только зум и сдвиг со стопками сверх бюджета.
        private void HandleViewMoved()
        {
            var scale = graphView.viewTransform.scale.x;
            var isZooming = !Mathf.Approximately(scale, lastScale);
            lastScale = scale;

            if (!isZooming && shownStackCount <= StacksShownWhilePanning)
            {
                Refresh();
                return;
            }

            settle.ExecuteLater(SettleMilliseconds);

            if (!isHiddenForMotion)
            {
                isHiddenForMotion = true;
                Refresh();
            }
        }

        /// <summary>Холст замер — вернуть стопки. Зовёт таймер; открыт для тестов, где таймеры не идут.</summary>
        internal void ShowAfterMotion()
        {
            isHiddenForMotion = false;
            settle.Pause();
            Refresh();
        }


        // ── Ноды ─────────────────────────────────────────────────────────

        // Холст пересобран — элементы новые: следим за местом и размером каждого.
        private void WatchElements()
        {
            graphView.graphElements.ForEach(element => element.RegisterCallback<GeometryChangedEvent>(HandleElementGeometryChanged));
            refreshAfterLayout.ExecuteLater(0);
        }

        // Группа двигает много нод разом — пересчёт один, после раскладки.
        private void HandleElementGeometryChanged(GeometryChangedEvent geometryEvent)
        {
            refreshAfterLayout.ExecuteLater(0);
        }
    }
}
