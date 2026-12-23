// 常用插件模块：Cysharp UniTask 2.5.12（嵌入包 Packages/com.cysharp.unitask）
// 实际用途：
//   1) 每 60 秒用 UniTask.Delay(ignoreTimeScale:true) 异步循环，把 users.json 复制到 users_autobackup.json（不改手动备份 users_backup.json）
//   2) 应用失焦 / 进入后台时立刻异步备份一次（移动端/切窗口场景）
//   3) 取消令牌：退出或销毁时取消循环，避免悬挂任务
using System;
using System.IO;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Scavenger
{
    public class UniTaskAutoSave : MonoBehaviour
    {
        CancellationTokenSource cts;
        float lastAutoSaveAt;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindObjectOfType<UniTaskAutoSave>() != null) return;
            var go = new GameObject("UniTaskAutoSave");
            DontDestroyOnLoad(go);
            go.AddComponent<UniTaskAutoSave>();
        }

        void Start()
        {
            cts = new CancellationTokenSource();
            RunAsync(cts.Token).Forget();
        }

        void OnDestroy()
        {
            if (cts != null) { cts.Cancel(); cts.Dispose(); cts = null; }
        }

        async UniTask RunAsync(CancellationToken ct)
        {
            try
            {
                // UniTask 异步延时循环：每 60 秒自动备份一次（无视 timeScale，暂停/弹窗时也照常计时）
                while (!ct.IsCancellationRequested)
                {
                    await UniTask.Delay(TimeSpan.FromSeconds(60), ignoreTimeScale: true, cancellationToken: ct);
                    AutoSaveNow("定时");
                }
            }
            catch (OperationCanceledException) { }
        }

        void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) AutoSaveNow("失焦");
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) AutoSaveNow("暂停");
        }

        // 真正的自动备份（只复制文件，不牺牲手动备份槽）
        void AutoSaveNow(string reason)
        {
            try
            {
                var c = UserDatabase.Current;
                if (c == null || c.isGuest || string.IsNullOrEmpty(c.username)) return;
                if (!File.Exists(SaveSystem.UsersPath)) return;
                if (Time.realtimeSinceStartup - lastAutoSaveAt < 1f) return;   // 失焦+暂停连续触发只备份一次
                lastAutoSaveAt = Time.realtimeSinceStartup;
                File.Copy(SaveSystem.UsersPath, SaveSystem.AutoBackupPath, true);
                Debug.Log("[UniTaskAutoSave] 已自动备份(" + reason + ") → " + SaveSystem.AutoBackupPath);
            }
            catch (Exception e) { Debug.LogWarning("[UniTaskAutoSave] 自动备份失败: " + e.Message); }
        }
    }
}
