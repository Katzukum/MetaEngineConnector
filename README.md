# mate-engine-remote-api — WebSocket remote control for Mate-Engine

This repository provides a Unity-side WebSocket bridge and example clients to remotely control avatars in the Mate-Engine project.

What this contains
- unity-plugin/: A ready-to-drop Unity plugin (C#) that starts a local WebSocket server and routes JSON commands to Mate-Engine avatar controllers (AvatarDanceHandler, AvatarSwayController, etc).
- python-client/: Minimal example Python client showing how to send commands.
- rust-client/: Minimal Rust example showing how to connect and send a command.
- api_spec.md: JSON message formats and command list.
- docs/: Integration instructions for adding the plugin into Mate-Engine.

Security & defaults
- Server binds to 127.0.0.1 by default on port 8080.
- Optional API token supported (first message in WebSocket or token field).
- Keep the machine firewall and usage policy in mind if exposing beyond localhost.

Quick start (local)
1. Copy the contents of `unity-plugin/Assets/Plugins/` into your Mate-Engine project's `Assets/Plugins/` (or import as a package).
2. In the Unity Editor, add an empty GameObject named `RemoteApiBootstrap` and attach:
   - `MainThreadDispatcher` (script)
   - `ExternalControlServer` (script)
3. Configure port/token via the ExternalControlServer inspector and run the Editor / build.
4. Use the python client example to connect: `python python-client/client.py`.

See `unity-plugin/docs/integration.md` for full install steps and troubleshooting.

Repository layout
- unity-plugin/
  - Assets/Plugins/ExternalControlServer.cs
  - Assets/Plugins/MainThreadDispatcher.cs
  - Assets/Plugins/RemoteAvatarAdapter.cs
  - unity-plugin/docs/integration.md
- python-client/
  - client.py
- rust-client/
  - src/main.rs
  - Cargo.toml
- api_spec.md
- .gitignore