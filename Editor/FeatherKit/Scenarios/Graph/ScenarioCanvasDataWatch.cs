using UnityEditor;

namespace FeatherKit.EditorTools
{
    /// <summary>
    /// Не отстал ли холст от данных — часть ScenarioGraphView.
    /// - граф поменяли в обход холста (откат префаба, второе окно, инспектор) — пересобрать
    /// - undo задел граф или привязки — пересобрать; чужой undo (сдвиг объекта в сцене) холст не трогает
    /// </summary>
    internal class ScenarioCanvasDataWatch
    {
        private readonly ScenarioGraphView graphView;
        private long shownFingerprint;
        private long shownDirtyCount;


        public ScenarioCanvasDataWatch(ScenarioGraphView graphView)
        {
            this.graphView = graphView;
        }


        private ScenarioGraphHost Host => graphView.Host;


        // ── Запомнить показанное ─────────────────────────────────────────

        /// <summary>Холст сам показал правку без пересборки (сдвиг, набор текста) — проверке данных пересобирать незачем.</summary>
        public void RememberShownData()
        {
            shownFingerprint = FingerprintOf(Host);
            RememberDirtyCount();
        }

        /// <summary>Поле ноды поправили через привязку — холст уже это показал: следующий чужой undo не повод пересобирать.</summary>
        public void RememberDirtyCount()
        {
            shownDirtyCount = DirtyCountOf(Host);
        }


        // ── Пересобрать, если отстал ─────────────────────────────────────

        /// <summary>Граф поменяли в обход холста — пересобрать.</summary>
        public void RebuildIfDataChanged()
        {
            // Пересборка посреди набора текста пересоздаст поле под курсором; проверка повторится, когда фокус уйдёт.
            if (graphView.IsTypingText && EditorWindow.focusedWindow == graphView.Window)
                return;

            if (FingerprintOf(Host) != shownFingerprint)
                graphView.Rebuild();
        }

        /// <summary>Undo, не задевший граф и привязки, холст не пересобирает.</summary>
        public void RebuildIfUndoTouchedGraph()
        {
            if (DirtyCountOf(Host) != shownDirtyCount)
                graphView.Rebuild();
        }


        // ── Отпечаток и счётчик правок ───────────────────────────────────

        // Привязки объекта правят и в инспекторе Scenario: его счётчик правок — в отпечаток, иначе предупреждения отстанут.
        private static long FingerprintOf(ScenarioGraphHost host)
        {
            if (host is not { IsAlive: true })
                return 0L;

            var bindingsVersion = host.Bindings != null ? EditorUtility.GetDirtyCount(host.Bindings.Scenario) : 0;

            return ScenarioGraphFingerprint.Of(host.Graph) * 31L + bindingsVersion;
        }

        // Undo тоже растит счётчик правок объекта — так видно, задел ли он наш граф.
        private static long DirtyCountOf(ScenarioGraphHost host)
        {
            if (host is not { IsAlive: true })
                return 0L;

            var bindingsCount = host.Bindings != null ? EditorUtility.GetDirtyCount(host.Bindings.Scenario) : 0;

            return EditorUtility.GetDirtyCount(host.Owner) * 31L + bindingsCount;
        }
    }
}
