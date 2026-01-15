#!/usr/bin/env python3
"""
Minimal Python WebSocket client example (requires websocket-client)
pip install websocket-client
"""
import json
import time
import websocket

WS_URL = "ws://127.0.0.1:8080/"

def on_message(ws, message):
    print("RECV:", message)

def on_open(ws):
    print("Connected, requesting avatar list")
    req = {"request_id":"1", "command":"list_avatars"}
    ws.send(json.dumps(req))
    time.sleep(0.2)

    # Example: try to play stable id (replace avatar id and stable_id as appropriate)
    # Wait for the list_avatars response first to know avatar IDs.
    # Example hard-coded send:
    cmd = {"request_id":"2", "command":"play_by_stable_id", "avatar_id":"Model#0", "stable_id":"dance_03"}
    ws.send(json.dumps(cmd))

if __name__ == "__main__":
    ws = websocket.WebSocketApp(WS_URL, on_open=on_open, on_message=on_message)
    ws.run_forever()