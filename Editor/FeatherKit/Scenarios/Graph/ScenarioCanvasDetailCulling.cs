using UnityEngine.UIElements;

namespace FeatherKit.EditorTools
{
    /// <summary>
    /// Не рисовать поля нод (IMGUI), которых не видно или не прочесть, — часть ScenarioGraphView.
    /// - за краем холста — отсекает сам Unity (cullingEnabled), в том числе у ноды, которую перетащили на экран
    /// - при сильном отдалении — не рисуются; видны шапки, сводки и провода
    /// Размер нод не меняется — провода на месте.
    /// </summary>
    internal class ScenarioCanvasDetailCulling
    {
        /// <summary>Мельче этого масштаба поля блоков не прочесть.</summary>
        public const float DetailScale = 0.6f;

        private readonly ScenarioGraphView graphView;
        private bool showsDetails = true;


        public ScenarioCanvasDetailCulling(ScenarioGraphView graphView)
        {
            this.graphView = graphView;

            graphView.viewTransformChanged += _ => RefreshIfZoomCrossedDetailScale();
            graphView.Rebuilt += () => graphView.schedule.Execute(Refresh);
        }


        /// <summary>Применить порог отдаления ко всем полям нод на холсте.</summary>
        public void Refresh()
        {
            showsDetails = graphView.viewTransform.scale.x >= DetailScale;

            graphView.contentViewContainer.Query<IMGUIContainer>().ForEach(container =>
            {
                container.cullingEnabled = true;
                container.visible = showsDetails;
            });
        }


        // Обход всех полей — только когда масштаб перешёл порог, а не на каждый кадр движения.
        private void RefreshIfZoomCrossedDetailScale()
        {
            if (graphView.viewTransform.scale.x >= DetailScale != showsDetails)
                Refresh();
        }
    }
}
