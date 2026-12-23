// 编辑器启动引导：在 Unity 加载工程时自动配置 MCP for Unity 插件，
// 使其以本地 Server 源码离线启动 HTTP 桥（127.0.0.1:8080），并自动连接。
// 这样无需手动点击 MCP 窗口即可让 AI 通过 MCP 驱动 Unity。
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace Scavenger
{
    [InitializeOnLoad]
    public static class McpBootstrapper
    {
        static McpBootstrapper()
        {
            // 使用本地 Server 源码（离线可用，避免 PyPI 网络依赖）
            string serverPath = "C:/Users/30143/Downloads/unity-mcp-beta/unity-mcp-beta/Server";
            EditorPrefs.SetString("MCPForUnity.GitUrlOverride", serverPath);

            // 启用 HTTP 传输（默认 127.0.0.1:8080，与外部 unitymcp 连接一致）
            EditorPrefs.SetBool("MCPForUnity.UseHttpTransport", true);

            // 开机自动启动 HTTP 服务器与桥
            EditorPrefs.SetBool("MCPForUnity.AutoStartOnLoad", true);
        }
    }
}
#endif
