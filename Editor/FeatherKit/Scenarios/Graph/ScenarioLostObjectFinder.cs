using System;
using FeatherKit.Scenarios;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace FeatherKit.EditorTools
{
    /// <summary>
    /// Помнит постоянный адрес открытого объекта и находит объект заново, когда сцену пересоздали, — часть ScenarioGraphWindow.
    /// - адрес — GlobalObjectId: у несохранённого объекта и у объекта в правке префаба его нет
    /// - поиск небыстрый: один раз, и снова — только когда окно разрешит
    /// </summary>
    [Serializable]
    internal class ScenarioLostObjectFinder
    {
        private const int SceneObjectIdentifierType = 2;

        [SerializeField] private string address;

        [NonSerialized] private bool canFind = true;


        // ── Адрес ────────────────────────────────────────────────────────

        public void Remember(Object scenarioOrGraphFile)
        {
            address = AddressOf(scenarioOrGraphFile);
        }

        /// <summary>Окно из раскладки, сохранённой до адреса: ссылка жива, адреса ещё нет.</summary>
        public void RememberIfUnknown(Object scenarioOrGraphFile)
        {
            if (string.IsNullOrEmpty(address))
                Remember(scenarioOrGraphFile);
        }

        /// <summary>Постоянный адрес объекта. Пусто — адреса нет.</summary>
        public static string AddressOf(Object scenarioOrGraphFile)
        {
            if (scenarioOrGraphFile == null)
                return "";

            // Адрес объекта в правке префаба ведёт в файл префаба, а не в открытую копию.
            if (scenarioOrGraphFile is Component component && PrefabStageUtility.GetPrefabStage(component.gameObject) != null)
                return "";

            var globalId = GlobalObjectId.GetGlobalObjectIdSlow(scenarioOrGraphFile);

            return globalId.identifierType != 0 && globalId.targetObjectId != 0 ? globalId.ToString() : "";
        }


        // ── Поиск ────────────────────────────────────────────────────────

        /// <summary>Объект мог вернуться: открыли сцену, сменился режим игры, поменяли иерархию.</summary>
        public void AllowFinding()
        {
            canFind = true;
        }

        public bool TryFind(out Object found)
        {
            found = null;

            if (!canFind)
                return false;

            canFind = false;
            found = FindByAddress(address);

            return found != null;
        }

        /// <summary>Сценарий или граф-файл по адресу. Null — объекта нет или его сцена не загружена.</summary>
        public static Object FindByAddress(string address)
        {
            if (string.IsNullOrEmpty(address) || !GlobalObjectId.TryParse(address, out var globalId) || !IsSceneLoaded(globalId))
                return null;

            var found = GlobalObjectId.GlobalObjectIdentifierToObjectSlow(globalId);

            return found is Scenario or ScenarioGraphAsset ? found : null;
        }

        // Сцена закрыта — искать в ней нечего, а сам поиск по адресу небыстрый.
        private static bool IsSceneLoaded(GlobalObjectId globalId)
        {
            if (globalId.identifierType != SceneObjectIdentifierType)
                return true;

            return SceneManager.GetSceneByPath(AssetDatabase.GUIDToAssetPath(globalId.assetGUID)).isLoaded;
        }
    }
}
