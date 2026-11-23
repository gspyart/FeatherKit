using System.Collections.Generic;
using System.Linq;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

namespace FeatherKit.EditorTools
{
    /// <summary>
    /// Подсказки поверх холста — часть ScenarioGraphView: что делать в пустом графе и строка состояния внизу.
    /// - масштаб (клик — 100 %), сколько нод и сколько выделено
    /// - «⚠ N» — ноды и переменные с проблемами; клик ведёт к следующей: к ноде на холсте или к строке панели переменных
    /// - справа — главные клавиши холста
    /// </summary>
    internal class ScenarioCanvasOverlay
    {
        private const string EmptyGraphHint = "Right-click or Space — add a node   ·   C — comment";
        private static readonly string KeysHint = $"Space add · C comment · {ScenarioCanvasNavigator.ActionKeyName}G group · F2 rename · "
                                                  + $"{ScenarioCanvasNavigator.ActionKeyName}F find · A frame all · F frame selected · Del delete";

        private readonly ScenarioGraphView graphView;
        private readonly Label emptyHint;
        private readonly Button zoomButton;
        private readonly Label countsLabel;
        private readonly Button problemsButton;
        private int lastShownProblemIndex = -1;
        private int nodeCount;


        public ScenarioCanvasOverlay(ScenarioGraphView graphView)
        {
            this.graphView = graphView;

            emptyHint = new Label(EmptyGraphHint) { pickingMode = PickingMode.Ignore };
            emptyHint.AddToClassList("scenario-overlay__hint");
            graphView.Add(emptyHint);

            var statusBar = new VisualElement();
            statusBar.AddToClassList("scenario-status-bar");

            zoomButton = StatusButton(graphView.Framing.ZoomToActualSize, $"Zoom — click for 100% ({ScenarioCanvasNavigator.ActionKeyName}0)");
            countsLabel = new Label();
            countsLabel.AddToClassList("scenario-status-bar__item");
            problemsButton = StatusButton(ShowNextProblem, "Nodes and variables with problems — click to go to the next one");

            var keys = new Label(KeysHint);
            keys.AddToClassList("scenario-status-bar__keys");

            statusBar.Add(zoomButton);
            statusBar.Add(countsLabel);
            statusBar.Add(problemsButton);
            statusBar.Add(keys);
            graphView.Add(statusBar);

            // Движение холста меняет только масштаб: пересчёт нод и проблем на каждый кадр ему не нужен.
            graphView.viewTransformChanged += _ => RefreshZoom();
            graphView.Rebuilt += Refresh;
            graphView.SelectionChanged += RefreshCounts;
        }


        public void Refresh()
        {
            nodeCount = graphView.nodes.ToList().Count;
            var problemCount = ProblemTargets().Count;

            emptyHint.style.display = graphView.Editing != null && nodeCount == 0 && !graphView.graphElements.Any(element => element is ScenarioNoteView)
                ? DisplayStyle.Flex
                : DisplayStyle.None;

            RefreshZoom();
            RefreshCounts();

            problemsButton.text = $"⚠ {problemCount}";
            problemsButton.style.display = problemCount > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }

        // Число нод меняется только пересборкой — его берём из Refresh, а не обходим холст на каждое выделение.
        private void RefreshCounts()
        {
            countsLabel.text = $"{nodeCount} nodes · {graphView.selection.Count} selected";
        }

        private void RefreshZoom()
        {
            zoomButton.text = $"{Mathf.RoundToInt(graphView.viewTransform.scale.x * 100f)}%";
        }


        // ── Действия ─────────────────────────────────────────────────────

        private void ShowNextProblem()
        {
            var targets = ProblemTargets();

            if (targets.Count == 0)
                return;

            lastShownProblemIndex = (lastShownProblemIndex + 1) % targets.Count;
            var target = targets[lastShownProblemIndex];

            if (target is string variableId)
            {
                graphView.Blackboard.ShowVariable(variableId);
                return;
            }

            var nodeView = graphView.nodes.FirstOrDefault(node => NodeIdOf(node) == (int)target);

            if (nodeView == null)
                return;

            graphView.ClearSelection();
            graphView.AddToSelection(nodeView);
            graphView.Framing.FrameSelectedOrAll();
        }

        // Ноды (id) и переменные (id строкой) с проблемами. Пропавшие ноды — тоже проблема, хоть проверка графа их и не видит.
        private List<object> ProblemTargets()
        {
            var nodeIds = graphView.Problems.Where(problem => problem.VariableId == null).Select(problem => problem.NodeId)
                .Concat(graphView.nodes.OfType<ScenarioMissingNodeView>().Select(node => node.NodeId))
                .Distinct()
                .Cast<object>();

            var variableIds = graphView.Problems.Where(problem => problem.VariableId != null).Select(problem => problem.VariableId)
                .Distinct();

            return nodeIds.Concat(variableIds).ToList();
        }

        private static int NodeIdOf(Node node)
        {
            return node switch
            {
                ScenarioNodeView scenarioNode => scenarioNode.NodeId,
                ScenarioMissingNodeView missingNode => missingNode.NodeId,
                _ => 0
            };
        }


        private static Button StatusButton(System.Action clicked, string tooltip)
        {
            var button = new Button(clicked) { tooltip = tooltip };
            button.AddToClassList("scenario-status-bar__button");

            return button;
        }
    }
}
