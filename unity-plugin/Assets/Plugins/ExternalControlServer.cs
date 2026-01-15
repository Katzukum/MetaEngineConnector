using System;
using Newtonsoft.Json.Linq;
using UnityEngine;
using WebSocketSharp.Server;
using WebSocketSharp;

/// <summary>
/// ExternalControlServer: runs a WebSocket server and routes JSON commands into Unity via MainThreadDispatcher.
/// Drop this script into Assets/Plugins/ and attach to a persistent GameObject.
/// Requires websocket-sharp and Newtonsoft.Json.
/// </summary>
public class ExternalControlServer : MonoBehaviour
{
    WebSocketServer wssv;
    public int port = 8080;
    public bool bindToLocalhost = true;
    [Tooltip("Optional API token; if set clients must authenticate.")]
    public string apiToken = "";

    RemoteAvatarAdapter adapter;

    void Awake()
    {
        // Create adapter early
        adapter = new RemoteAvatarAdapter();
    }

    void Start()
    {
        try
        {
            var address = bindToLocalhost ? System.Net.IPAddress.Loopback : System.Net.IPAddress.Any;
            wssv = new WebSocketServer(address, port);
            wssv.AddWebSocketService<ControlBehavior>("/", () => new ControlBehavior(apiToken, this));
            wssv.Start();
            Debug.Log($"[ExternalControlServer] WebSocket server started at ws://{(bindToLocalhost ? "127.0.0.1" : "0.0.0.0")}:{port}/");
        }
        catch (Exception ex)
        {
            Debug.LogError("[ExternalControlServer] Failed to start WebSocket server: " + ex);
        }
    }

    void OnDestroy()
    {
        if (wssv != null && wssv.IsListening)
        {
            try { wssv.Stop(); } catch { }
            Debug.Log("[ExternalControlServer] Server stopped");
        }
    }

    // Main dispatcher entrypoint: will be called from ControlBehavior thread context and marshal to main thread
    public void HandleCommand(JObject cmd, Action<JObject> respond)
    {
        // Authentication check is performed in connection behavior for convenience (or by message token)
        // All commands that modify Unity objects must be executed on main thread.

        var command = cmd.Value<string>("command") ?? "";
        var requestId = cmd.Value<string>("request_id") ?? "";

        MainThreadDispatcher.Instance.Enqueue(() =>
        {
            JObject resp;
            try
            {
                switch (command)
                {
                    case "list_avatars":
                    {
                        var arr = adapter.ListAvatars();
                        resp = new JObject { ["request_id"] = requestId, ["status"] = "ok", ["data"] = new JObject { ["avatars"] = arr } };
                        break;
                    }
                    case "play_by_stable_id":
                    {
                        string avatarId = cmd.Value<string>("avatar_id");
                        string stableId = cmd.Value<string>("stable_id");
                        resp = adapter.PlayByStableId(avatarId, stableId);
                        resp["request_id"] = requestId;
                        break;
                    }
                    case "play_index":
                    {
                        string avatarId = cmd.Value<string>("avatar_id");
                        int index = cmd.Value<int?>("index") ?? -1;
                        resp = adapter.PlayIndex(avatarId, index);
                        resp["request_id"] = requestId;
                        break;
                    }
                    case "stop":
                    {
                        string avatarId = cmd.Value<string>("avatar_id");
                        resp = adapter.Stop(avatarId);
                        resp["request_id"] = requestId;
                        break;
                    }
                    case "toggle_sway":
                    {
                        string avatarId = cmd.Value<string>("avatar_id");
                        bool enabled = cmd.Value<bool?>("enabled") ?? true;
                        resp = adapter.ToggleSway(avatarId, enabled);
                        resp["request_id"] = requestId;
                        break;
                    }
                    case "get_playback_info":
                    {
                        string avatarId = cmd.Value<string>("avatar_id");
                        resp = adapter.GetPlaybackInfo(avatarId);
                        resp["request_id"] = requestId;
                        break;
                    }
                    case "set_parameter":
                    {
                        string avatarId = cmd.Value<string>("avatar_id");
                        string param = cmd.Value<string>("parameter");
                        float value = cmd.Value<float?>("value") ?? 0f;
                        resp = adapter.SetParameter(avatarId, param, value);
                        resp["request_id"] = requestId;
                        break;
                    }
                    default:
                    {
                        resp = new JObject { ["request_id"] = requestId, ["status"] = "error", ["message"] = $"unknown command: {command}" };
                        break;
                    }
                }
            }
            catch (Exception ex)
            {
                resp = new JObject { ["request_id"] = requestId, ["status"] = "error", ["message"] = ex.Message };
            }

            // send response back
            try
            {
                respond(resp);
            }
            catch (Exception ex)
            {
                Debug.LogError("[ExternalControlServer] Failed to send response: " + ex);
            }
        });
    }
}

/// <summary>
/// WebSocket behavior: parse JSON messages and forward to server.HandleCommand.
/// The ControlBehavior executes on a threadpool thread created by websocket-sharp; responses are sent back on that thread
/// after being marshalled to Unity main thread by ExternalControlServer.HandleCommand.
/// </summary>
public class ControlBehavior : WebSocketBehavior
{
    readonly string expectedToken;
    readonly ExternalControlServer server;
    bool authenticated = false;

    public ControlBehavior(string token, ExternalControlServer server)
    {
        expectedToken = token;
        this.server = server;
        IgnoreExtensions = true;
        WaitTime = TimeSpan.FromSeconds(5);
    }

    protected override void OnOpen()
    {
        base.OnOpen();
        Send(new JObject { ["status"] = "connected", ["message"] = "send auth (if required) or commands" }.ToString());
    }

    protected override void OnMessage(MessageEventArgs e)
    {
        try
        {
            JObject req = JObject.Parse(e.Data);

            // Authenticate if needed: either send an explicit auth command or include token field
            if (!string.IsNullOrEmpty(expectedToken) && !authenticated)
            {
                var cmd = req.Value<string>("command");
                string token = req.Value<string>("token");
                if (string.Equals(cmd, "auth", StringComparison.OrdinalIgnoreCase) && token == expectedToken)
                {
                    authenticated = true;
                    Send(new JObject { ["status"] = "ok", ["message"] = "authenticated" }.ToString());
                    return;
                }
                else if (token == expectedToken)
                {
                    authenticated = true;
                }
                else
                {
                    Send(new JObject { ["status"] = "error", ["message"] = "authentication required" }.ToString());
                    Context.WebSocket.Close();
                    return;
                }
            }

            // Forward to server; server will marshal to main thread and call 'respond' callback to send reply
            server.HandleCommand(req, (resp) =>
            {
                try
                {
                    Send(resp.ToString());
                }
                catch (Exception ex)
                {
                    Debug.LogError("[ControlBehavior] Send failed: " + ex);
                }
            });
        }
        catch (Exception ex)
        {
            Send(new JObject { ["status"] = "error", ["message"] = "bad request: " + ex.Message }.ToString());
        }
    }
}