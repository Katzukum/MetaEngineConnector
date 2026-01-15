# Integration notes — unity-plugin for Mate-Engine

1) Required third-party DLLs
- websocket-sharp (server build) — place `websocket-sharp.dll` into `Assets/Plugins/`.
  - https://github.com/sta/websocket-sharp
- Newtonsoft.Json (`Newtonsoft.Json.dll`) — place in `Assets/Plugins/` (or use Unity package for JSON).
  - Alternatively adapt plugin to `UnityEngine.JsonUtility` if you prefer (less flexible).

2) Installing plugin files
- Copy the contents of `unity-plugin/Assets/Plugins/` into `Assets/Plugins/` of Mate-Engine.

3) Bootstrap in scene
- Create an empty GameObject named `RemoteApiBootstrap`.
- Attach `MainThreadDispatcher` and `ExternalControlServer` components to it.
- Configure `port` and `bindToLocalhost` in the inspector. If you set an `apiToken`, clients must authenticate.

4) Behavior & expected results
- When running Editor or a standalone build, the server will open a WebSocket at ws://127.0.0.1:8080/ by default.
- Use the Python example to list avatars and play dances.

5) Troubleshooting
- If commands return avatar not found:
  - The adapter tries to locate `AvatarDanceHandler` instances. If your avatar is not found by that handler, add `RemoteAvatarAdapter` (script) to the avatar root or ensure the Custom Dance Player is in the scene.
- If websocket-sharp conflicts on IL2CPP builds:
  - Use a different approach (native HTTP + sockets or a supported socket library). Desktop Editor and Standalone Mono builds are supported.

6) Extending
- Add support for other controllers by updating `RemoteAvatarAdapter.cs` to call specific public APIs of other components.