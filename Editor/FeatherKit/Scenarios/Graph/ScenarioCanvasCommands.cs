using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

namespace FeatherKit.EditorTools
{
    /// <summary>
    /// Команды над выделенным на холсте — часть ScenarioGraphView: переименовать и найти ноду по имени.
    /// - F2 и команда Rename меню Edit — переименовать ноду, рамку или переменную
    /// - Cmd/Ctrl+F и команда Find — поиск ноды (ScenarioNodeFinder, его жизнь — здесь)
    /// </summary>
    internal class ScenarioCanvasCommands
    {
        private const string RenameCommand = "Rename";
        private const string FindCommand = "Find";
        private const double RepeatedCommandSeconds = 0.3d;

        private readonly ScenarioGraphView graphView;
        private readonly ScenarioNodeFinder nodeFinder;
        private string lastCommand;
        private double lastCommandTime = double.MinValue;


        public ScenarioCanvasCommands(ScenarioGraphView graphView)
        {
            this.graphView = graphView;
            nodeFinder = ScenarioNodeFinder.Create(graphView);

            graphView.RegisterCallback<KeyDownEvent>(HandleKeyDown, TrickleDown.TrickleDown);
            graphView.RegisterCallback<ValidateCommandEvent>(HandleValidateCommand);
            graphView.RegisterCallback<ExecuteCommandEvent>(HandleExecuteCommand);
        }


        // ── Клавиши и команды меню ───────────────────────────────────────

        private void HandleKeyDown(KeyDownEvent keyEvent)
        {
            if (graphView.IsTypingText)
                return;

            if (keyEvent.keyCode == KeyCode.F2 && !ScenarioCanvasNavigator.HasModifiers(keyEvent))
                Run(RenameCommand);
            else if (keyEvent.keyCode == KeyCode.F && ScenarioCanvasNavigator.IsActionKeyOnly(keyEvent))
                Run(FindCommand);
            else
                return;

            keyEvent.StopImmediatePropagation();
        }

        // Validate без ответа «умею» — и пункт меню Edit не пришлёт Execute.
        private void HandleValidateCommand(ValidateCommandEvent commandEvent)
        {
            if (!IsOwnCommand(commandEvent.commandName) || graphView.IsTypingText)
                return;

            // Rename без единственного выделенного — пункт меню серый, а не немой.
            if (commandEvent.commandName == RenameCommand && graphView.selection.Count != 1)
                return;

            commandEvent.StopPropagation();
            commandEvent.imguiEvent?.Use();
        }

        private void HandleExecuteCommand(ExecuteCommandEvent commandEvent)
        {
            if (!IsOwnCommand(commandEvent.commandName) || graphView.IsTypingText)
                return;

            Run(commandEvent.commandName);
            commandEvent.StopPropagation();
            commandEvent.imguiEvent?.Use();
        }

        private static bool IsOwnCommand(string commandName)
        {
            return commandName == RenameCommand || commandName == FindCommand;
        }

        // Одно нажатие может прийти и клавишей, и командой меню Edit — второй раз не выполняем.
        private void Run(string command)
        {
            var now = EditorApplication.timeSinceStartup;

            if (command == lastCommand && now - lastCommandTime < RepeatedCommandSeconds)
                return;

            lastCommand = command;
            lastCommandTime = now;

            if (command == RenameCommand)
                RenameSelected();
            else
                nodeFinder.Open(graphView.NodeCreation.CanvasToScreen(graphView.Navigator.LastMousePosition));
        }


        // ── Переименовать ────────────────────────────────────────────────

        /// <summary>Переименовать выделенное, если оно одно: ноду, рамку или переменную.</summary>
        public void RenameSelected()
        {
            if (graphView.Editing == null || graphView.selection.Count != 1)
                return;

            switch (graphView.selection[0])
            {
                case ScenarioNodeView nodeView:
                    nodeView.StartRenaming();
                    break;

                case Group group:
                    group.FocusTitleTextField();
                    break;

                case BlackboardField variableField:
                    variableField.OpenTextEditor();
                    break;
            }
        }


        // ── Закрыть ──────────────────────────────────────────────────────

        public void Dispose()
        {
            Object.DestroyImmediate(nodeFinder);
        }
    }
}
