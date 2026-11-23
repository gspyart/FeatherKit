using System.Collections.Generic;
using System.Linq;
using UnityEditor.Experimental.GraphView;
using UnityEngine;

namespace FeatherKit.EditorTools
{
    /// <summary>
    /// Поиск ноды на холсте по имени — Cmd/Ctrl+F: выбрал строку — нода выделена и в кадре.
    /// Живёт столько же, сколько холст: создаёт и уничтожает ScenarioGraphView.
    /// </summary>
    internal class ScenarioNodeFinder : ScriptableObject, ISearchWindowProvider
    {
        private const string TreeTitle = "Find Node";

        private ScenarioGraphView graphView;


        public static ScenarioNodeFinder Create(ScenarioGraphView graphView)
        {
            var finder = CreateInstance<ScenarioNodeFinder>();
            finder.hideFlags = HideFlags.HideAndDontSave;
            finder.graphView = graphView;

            return finder;
        }


        public void Open(Vector2 screenPosition)
        {
            if (graphView.nodes.Any())
                SearchWindow.Open(new SearchWindowContext(screenPosition), this);
        }


        // Подпись строки — как шапка ноды: заголовок и сводка.
        public List<SearchTreeEntry> CreateSearchTree(SearchWindowContext context)
        {
            var tree = new List<SearchTreeEntry> { new SearchTreeGroupEntry(new GUIContent(TreeTitle)) };

            foreach (var node in graphView.nodes.OrderBy(node => node.title))
                tree.Add(new SearchTreeEntry(new GUIContent(EntryTextOf(node))) { level = 1, userData = node });

            return tree;
        }

        private static string EntryTextOf(Node node)
        {
            var summary = node is ScenarioNodeView nodeView ? nodeView.Header.SummaryText : null;

            return string.IsNullOrEmpty(summary) ? node.title : $"{node.title} — {summary}";
        }


        public bool OnSelectEntry(SearchTreeEntry entry, SearchWindowContext context)
        {
            if (entry.userData is not Node node || node.panel == null)
                return false;

            graphView.ClearSelection();
            graphView.AddToSelection(node);
            graphView.Framing.FrameSelectedOrAll();

            return true;
        }
    }
}
