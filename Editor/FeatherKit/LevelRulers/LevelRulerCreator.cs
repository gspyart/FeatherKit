using System;
using FeatherKit.LevelDesign;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FeatherKit.EditorTools
{
    /// <summary>
    /// Ставит линейки на уровень (<see cref="LevelRuler"/>):
    /// - <see cref="CreateRuler"/> — по двум точкам мира: инструмент Ruler в Live Builder, агенты через Unity MCP
    /// - меню GameObject → FeatherKit → Level Ruler — метровая линейка там, куда смотрит окно сцены
    /// Новая линейка — объект «Ruler N» с тегом EditorOnly на открытой сцене или в префабе, пивот посередине; отменяется Ctrl+Z.
    /// </summary>
    public static class LevelRulerCreator
    {
        private const string RulerNamePrefix = "Ruler ";
        private const string EditorOnlyTag = "EditorOnly";
        private const string CreateUndoName = "Create Level Ruler";

        // Длина линейки из меню, м: ложится вдоль X, дальше концы тянут ручками.
        private const float MenuRulerLength = 1f;


        // ── Линейка из кода ──────────────────────────────────────────────

        /// <summary>Линейка между двумя точками мира в корне открытой сцены или префаба. Для агентов: зовётся через Unity MCP.</summary>
        public static LevelRuler CreateRuler(Vector3 startPoint, Vector3 endPoint)
        {
            return CreateRulerUnder(null, startPoint, endPoint);
        }

        private static LevelRuler CreateRulerUnder(Transform parent, Vector3 startPoint, Vector3 endPoint)
        {
            var rulerObject = new GameObject(NextRulerName()) { tag = EditorOnlyTag };
            StageUtility.PlaceGameObjectInCurrentStage(rulerObject);

            if (parent != null)
                rulerObject.transform.SetParent(parent, false);

            rulerObject.transform.position = (startPoint + endPoint) / 2f;

            var ruler = rulerObject.AddComponent<LevelRuler>();
            ruler.StartPoint = startPoint;
            ruler.EndPoint = endPoint;

            Undo.RegisterCreatedObjectUndo(rulerObject, CreateUndoName);
            return ruler;
        }

        // Номер — следующий за самым большим: удалённые номера не занимаются заново.
        private static string NextRulerName()
        {
            var highestNumber = 0;

            foreach (var ruler in StageUtility.GetCurrentStageHandle().FindComponentsOfType<LevelRuler>())
            {
                if (!ruler.name.StartsWith(RulerNamePrefix, StringComparison.Ordinal))
                    continue;

                if (int.TryParse(ruler.name.Substring(RulerNamePrefix.Length), out var number))
                    highestNumber = Mathf.Max(highestNumber, number);
            }

            return RulerNamePrefix + (highestNumber + 1);
        }


        // ── Меню ─────────────────────────────────────────────────────────

        // ПКМ по объекту в иерархии — линейка ложится внутрь него.
        [MenuItem("GameObject/FeatherKit/Level Ruler", false, 20)]
        private static void CreateFromMenu(MenuCommand command)
        {
            var sceneView = SceneView.lastActiveSceneView;
            var center = sceneView != null ? sceneView.pivot : Vector3.zero;
            var halfLength = Vector3.right * (MenuRulerLength / 2f);
            var parent = command.context is GameObject contextObject ? contextObject.transform : null;

            var ruler = CreateRulerUnder(parent, center - halfLength, center + halfLength);
            Selection.activeGameObject = ruler.gameObject;
        }
    }
}
