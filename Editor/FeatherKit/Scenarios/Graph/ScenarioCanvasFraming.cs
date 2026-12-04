using System.Collections.Generic;
using System.Linq;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

namespace FeatherKit.EditorTools
{
    /// <summary>
    /// Что видно на холсте — часть ScenarioGraphView: сдвиг, зум и кадр.
    /// - показать весь граф, выделенное, 100 %; зум вокруг точки или центра в одних пределах
    /// - после открытия графа кадрирует, как только окно и ноды разложены
    /// Клавиши и мышь, которые это зовут, — у ScenarioCanvasNavigator.
    /// </summary>
    internal class ScenarioCanvasFraming
    {
        public const float MinScale = 0.15f;
        public const float MaxScale = 2f;

        private const float FramePadding = 40f;
        private const long FrameRetryMilliseconds = 100;

        private readonly ScenarioGraphView graphView;
        private IVisualElementScheduledItem frameAfterShow;


        public ScenarioCanvasFraming(ScenarioGraphView graphView)
        {
            this.graphView = graphView;
        }


        // ── Кадр ─────────────────────────────────────────────────────────

        /// <summary>Показать весь граф. Свой расчёт: стандартный FrameAll не отдаляет дальше 0.25 — большой граф не влезал.</summary>
        public void FrameWholeGraph()
        {
            TryFrameWholeGraph();
        }

        /// <summary>False — окно или ноды ещё не разложены, кадрировать не по чему. Пустой граф — готово.</summary>
        public bool TryFrameWholeGraph()
        {
            var elements = graphView.graphElements.Where(element => element is Node || element is ScenarioNoteView).ToList();

            return Frame(elements) || elements.Count == 0 && graphView.layout.width > 0f;
        }

        public void FrameSelectedOrAll()
        {
            var selected = graphView.selection.OfType<GraphElement>().Where(element => element is not Edge).ToList();

            if (selected.Count > 0)
                Frame(selected);
            else
                FrameWholeGraph();
        }

        // Скрытая вкладка или ноды без размеров: кадрировать не по чему — пробуем, пока окно не разложится.
        public void FrameWholeGraphOnceLaidOut()
        {
            frameAfterShow?.Pause();

            var isFramed = false;
            frameAfterShow = graphView.schedule.Execute(() => isFramed = TryFrameWholeGraph())
                .StartingIn(FrameRetryMilliseconds)
                .Every(FrameRetryMilliseconds)
                .Until(() => isFramed);
        }

        // Ближе 100 % не приближаем: маленький граф на весь экран читается хуже.
        private bool Frame(IEnumerable<GraphElement> elements)
        {
            var view = graphView.layout;
            Rect? bounds = null;

            foreach (var element in elements)
            {
                var area = element.ChangeCoordinatesTo(graphView.contentViewContainer, new Rect(Vector2.zero, element.layout.size));

                if (area.width > 0f && !float.IsNaN(area.x))
                    bounds = bounds.HasValue ? Union(bounds.Value, area) : area;
            }

            if (!bounds.HasValue || view.width <= 0f || view.height <= 0f)
                return false;

            var fitScale = Mathf.Min((view.width - 2f * FramePadding) / bounds.Value.width, (view.height - 2f * FramePadding) / bounds.Value.height);
            var scale = Mathf.Clamp(fitScale, MinScale, 1f);
            var position = view.size * 0.5f - bounds.Value.center * scale;

            graphView.UpdateViewTransform(position, new Vector3(scale, scale, 1f));

            return true;
        }

        private static Rect Union(Rect first, Rect second)
        {
            return Rect.MinMaxRect(Mathf.Min(first.xMin, second.xMin), Mathf.Min(first.yMin, second.yMin),
                Mathf.Max(first.xMax, second.xMax), Mathf.Max(first.yMax, second.yMax));
        }


        // ── Сдвиг и зум ──────────────────────────────────────────────────

        public void PanBy(Vector2 screenOffset)
        {
            var transform = graphView.viewTransform;
            graphView.UpdateViewTransform(transform.position + (Vector3)screenOffset, transform.scale);
        }


        /// <summary>Зум с точкой холста (в координатах холста), которая остаётся на месте.</summary>
        public void ZoomAround(Vector2 localPoint, float factor)
        {
            var transform = graphView.viewTransform;
            var oldScale = transform.scale.x;
            var newScale = Mathf.Clamp(oldScale * factor, MinScale, MaxScale);

            if (Mathf.Approximately(newScale, oldScale))
                return;

            var position = (Vector2)transform.position;
            var newPosition = localPoint - (localPoint - position) * (newScale / oldScale);

            graphView.UpdateViewTransform(newPosition, new Vector3(newScale, newScale, 1f));
        }

        public void ZoomAroundCenter(float factor)
        {
            ZoomAround(graphView.layout.size * 0.5f, factor);
        }

        public void ZoomToActualSize()
        {
            ZoomAroundCenter(1f / graphView.viewTransform.scale.x);
        }
    }
}
