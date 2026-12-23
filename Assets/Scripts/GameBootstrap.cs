// 入口引导：使用 RuntimeInitializeOnLoadMethod 自动初始化（无需场景中挂组件），
// 清理场景中预置的相机/灯光后构建游戏世界与 UI，直接进入主菜单。
using UnityEngine;

namespace Scavenger
{
    public static class GameBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            // 清理预置相机/灯光（场景自带的 SampleScene 相机与平行光）
            foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
                Object.Destroy(cam.gameObject);
            foreach (var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                Object.Destroy(light.gameObject);

            if (Game.Instance == null)
            {
                var go = new GameObject("Game");
                go.AddComponent<Game>();
            }
            Game.Instance.BuildWorld();

            if (GameUI.Instance == null)
            {
                var uiGo = new GameObject("GameUI");
                uiGo.AddComponent<GameUI>();
            }

            Game.Instance.net = new NetManager();
        }
    }
}
