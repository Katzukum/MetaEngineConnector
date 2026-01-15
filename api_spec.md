# API spec — WebSocket JSON commands for Mate-Engine remote control

All messages are JSON objects. Each request may include a `request_id` which the response will copy back for correlation.

Basic message envelope
- request:
  - { "request_id": "...", "command": "list_avatars", ... }
- response:
  - { "request_id": "...", "status": "ok" | "error", "data": {...}, "message": "..." }

Commands (examples)

1) list_avatars
- request:
  - { "request_id":"1", "command":"list_avatars" }
- response data:
  - { "avatars": [ { "id":"Model#0", "name":"Model", "gameobject_name":"Model" }, ... ] }

2) play_by_stable_id
- request:
  - { "request_id":"2", "command":"play_by_stable_id", "avatar_id":"Model#0", "stable_id":"dance_03" }
- response:
  - status ok | error

3) play_index
- request:
  - { "request_id":"3", "command":"play_index", "avatar_id":"Model#0", "index": 5 }
- response: ok/error

4) stop
- request:
  - { "request_id":"4", "command":"stop", "avatar_id":"Model#0" }
- notes: plugin attempts to call a stop method (TryStopPlay) or fallback to pausing the animator.

5) toggle_sway
- request:
  - { "request_id":"5", "command":"toggle_sway", "avatar_id":"Model#0", "enabled": true }

6) set_parameter
- request:
  - { "request_id":"6", "command":"set_parameter", "avatar_id":"Model#0", "parameter":"headBlend", "value":0.5 }
- behavior:
  - The adapter will try:
    1. Set an Animator float parameter if the avatar's Animator exposes a parameter with that name.
    2. Set a public field or property on any component on the avatar GameObject (via reflection).
    3. Return error if no target found.

7) get_playback_info
- request:
  - { "request_id":"7", "command":"get_playback_info", "avatar_id":"Model#0" }
- response data:
  - { "clip_name": "...", "time": 12.34, "length": 60.0, "is_playing": true }

Authentication
- If `ExternalControlServer.apiToken` is set, the client must include token in the initial message:
  - { "command":"auth", "token":"<token>" }
  - Or include token in every message as field `"token":"..."`.