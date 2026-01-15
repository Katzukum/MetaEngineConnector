using System;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Linq;
using UnityEngine;

/// <summary>
/// Adapter that knows how to operate on avatar GameObjects found in the scene using Mate-Engine types:
/// - CustomDancePlayer.AvatarDanceHandler (dance API)
/// - AvatarSwayController (sway)
/// This class contains helper operations invoked by the WebSocket server via MainThreadDispatcher.
/// Put this file under Assets/Plugins/ and it's ready to be used by ExternalControlServer.
/// </summary>
public class RemoteAvatarAdapter
{
    // Full name of the AvatarDanceHandler type in Mate-Engine
    const string DanceHandlerTypeName = "CustomDancePlayer.AvatarDanceHandler";

    readonly Type danceHandlerType;

    public RemoteAvatarAdapter()
    {
        danceHandlerType = AppDomain.CurrentDomain.GetAssemblies()
            .Select(a => a.GetType(DanceHandlerTypeName))
            .FirstOrDefault(t => t != null);
    }

    // Return list of avatars (id, name, gameobject_name)
    public JArray ListAvatars()
    {
        var arr = new JArray();

        // Find MonoBehaviour instances whose type.FullName == DanceHandlerTypeName
        var monoBehaviours = UnityEngine.Object.FindObjectsOfType<MonoBehaviour>(true);
        var handlers = monoBehaviours.Where(mb => mb != null && mb.GetType().FullName == DanceHandlerTypeName).ToArray();

        foreach (var mb in handlers)
        {
            var go = mb.gameObject;
            var id = $"{go.name}#{go.GetInstanceID()}";
            var entry = new JObject {
                ["id"] = id,
                ["name"] = go.name,
                ["gameobject_name"] = go.name
            };
            arr.Add(entry);
        }

        return arr;
    }

    // Find handler by avatar_id (id format: GameObjectName#instanceId)
    object FindDanceHandlerByAvatarId(string avatarId)
    {
        if (string.IsNullOrEmpty(avatarId)) return null;
        var parts = avatarId.Split('#');
        if (parts.Length != 2) return null;
        if (!int.TryParse(parts[1], out int iid)) return null;

        var monoBehaviours = UnityEngine.Object.FindObjectsOfType<MonoBehaviour>(true);
        var handlers = monoBehaviours.Where(mb => mb != null && mb.GetType().FullName == DanceHandlerTypeName).ToArray();
        foreach (var mb in handlers)
        {
            if (mb.gameObject.GetInstanceID() == iid) return mb;
        }
        return null;
    }

    // Play by stable id
    public JObject PlayByStableId(string avatarId, string stableId)
    {
        var resp = new JObject();
        var handler = FindDanceHandlerByAvatarId(avatarId);
        if (handler == null) { resp["status"] = "error"; resp["message"] = "avatar not found"; return resp; }

        // Expect PlayByStableId to exist as public or non-public method
        var mi = handler.GetType().GetMethod("PlayByStableId", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (mi != null)
        {
            mi.Invoke(handler, new object[] { stableId });
            resp["status"] = "ok";
            return resp;
        }

        resp["status"] = "error";
        resp["message"] = "PlayByStableId method not found on avatar handler";
        return resp;
    }

    // Play by index
    public JObject PlayIndex(string avatarId, int index)
    {
        var resp = new JObject();
        var handler = FindDanceHandlerByAvatarId(avatarId);
        if (handler == null) { resp["status"] = "error"; resp["message"] = "avatar not found"; return resp; }

        var mi = handler.GetType().GetMethod("PlayIndex", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (mi != null)
        {
            mi.Invoke(handler, new object[] { index });
            resp["status"] = "ok";
            return resp;
        }
        resp["status"] = "error";
        resp["message"] = "PlayIndex method not found on avatar handler";
        return resp;
    }

    // Try to stop dance (call TryStopPlay or use reflection fallback)
    public JObject Stop(string avatarId)
    {
        var resp = new JObject();
        var handler = FindDanceHandlerByAvatarId(avatarId);
        if (handler == null) { resp["status"] = "error"; resp["message"] = "avatar not found"; return resp; }

        var mi = handler.GetType().GetMethod("TryStopPlay", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (mi != null)
        {
            mi.Invoke(handler, new object[] { });
            resp["status"] = "ok";
            return resp;
        }

        // Fallback: try to find animator and pause
        var animatorField = handler.GetType().GetField("animator", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (animatorField != null)
        {
            var animator = animatorField.GetValue(handler) as Animator;
            if (animator != null)
            {
                animator.speed = 0f;
                resp["status"] = "ok";
                resp["message"] = "animator paused (fallback)";
                return resp;
            }
        }

        resp["status"] = "error";
        resp["message"] = "no stop method or animator to pause";
        return resp;
    }

    // Toggle AvatarSwayController (enable/disable) on avatar GameObject
    public JObject ToggleSway(string avatarId, bool enabled)
    {
        var resp = new JObject();
        var handlerMb = FindDanceHandlerByAvatarId(avatarId) as MonoBehaviour;
        if (handlerMb == null) { resp["status"] = "error"; resp["message"] = "avatar not found"; return resp; }

        var go = handlerMb.gameObject;
        var comps = go.GetComponentsInChildren<MonoBehaviour>(true);
        var sway = comps.FirstOrDefault(mb => mb != null && mb.GetType().Name == "AvatarSwayController");
        if (sway != null)
        {
            var behaviour = sway as Behaviour;
            if (behaviour != null)
            {
                behaviour.enabled = enabled;
                resp["status"] = "ok";
                return resp;
            }
        }

        resp["status"] = "error";
        resp["message"] = "AvatarSwayController not found on avatar";
        return resp;
    }

    // Get playback info (clip name, current time, length)
    public JObject GetPlaybackInfo(string avatarId)
    {
        var resp = new JObject();
        var handler = FindDanceHandlerByAvatarId(avatarId);
        if (handler == null) { resp["status"] = "error"; resp["message"] = "avatar not found"; return resp; }

        var getClipMi = handler.GetType().GetMethod("GetCurrentClip", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        var getTimeMi = handler.GetType().GetMethod("GetPlaybackTime", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        var getLengthMi = handler.GetType().GetMethod("GetPlaybackLength", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        var isPlayingProp = handler.GetType().GetProperty("IsPlaying", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

        string clipName = null;
        float time = 0f;
        float length = 0f;
        bool isPlaying = false;

        if (getClipMi != null)
        {
            var clip = getClipMi.Invoke(handler, null) as AnimationClip;
            clipName = clip != null ? clip.name : null;
        }
        if (getTimeMi != null) time = Convert.ToSingle(getTimeMi.Invoke(handler, null));
        if (getLengthMi != null) length = Convert.ToSingle(getLengthMi.Invoke(handler, null));
        if (isPlayingProp != null) isPlaying = Convert.ToBoolean(isPlayingProp.GetValue(handler));

        var data = new JObject {
            ["clip_name"] = clipName ?? JValue.CreateNull(),
            ["time"] = time,
            ["length"] = length,
            ["is_playing"] = isPlaying
        };
        resp["status"] = "ok";
        resp["data"] = data;
        return resp;
    }

    // Set parameter (Animator float or component field/property)
    public JObject SetParameter(string avatarId, string parameter, float value)
    {
        var resp = new JObject();
        var handlerMb = FindDanceHandlerByAvatarId(avatarId) as MonoBehaviour;
        if (handlerMb == null) { resp["status"] = "error"; resp["message"] = "avatar not found"; return resp; }
        var go = handlerMb.gameObject;

        // Try Animator param first (get animator from handler via reflection)
        var animatorField = handlerMb.GetType().GetField("animator", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (animatorField != null)
        {
            var animator = animatorField.GetValue(handlerMb) as Animator;
            if (animator != null)
            {
                var parms = animator.parameters;
                if (parms.Any(p => string.Equals(p.name, parameter, StringComparison.OrdinalIgnoreCase)))
                {
                    animator.SetFloat(parameter, value);
                    resp["status"] = "ok";
                    resp["message"] = "animator parameter set";
                    return resp;
                }
            }
        }

        // Try to set public fields or properties on components under the avatar GameObject
        var comps = go.GetComponentsInChildren<Component>(true);
        foreach (var c in comps)
        {
            var t = c.GetType();
            var field = t.GetField(parameter, BindingFlags.Instance | BindingFlags.Public | BindingFlags.IgnoreCase);
            if (field != null && (field.FieldType == typeof(float) || field.FieldType == typeof(double) || field.FieldType == typeof(int)))
            {
                if (field.FieldType == typeof(float)) field.SetValue(c, value);
                else if (field.FieldType == typeof(double)) field.SetValue(c, (double)value);
                else if (field.FieldType == typeof(int)) field.SetValue(c, (int)value);
                resp["status"] = "ok";
                resp["message"] = $"field {parameter} set on {t.Name}";
                return resp;
            }
            var prop = t.GetProperty(parameter, BindingFlags.Instance | BindingFlags.Public | BindingFlags.IgnoreCase);
            if (prop != null && prop.CanWrite)
            {
                try
                {
                    if (prop.PropertyType == typeof(float)) prop.SetValue(c, value);
                    else if (prop.PropertyType == typeof(double)) prop.SetValue(c, (double)value);
                    else if (prop.PropertyType == typeof(int)) prop.SetValue(c, (int)value);
                    else continue;
                    resp["status"] = "ok";
                    resp["message"] = $"property {parameter} set on {t.Name}";
                    return resp;
                }
                catch { }
            }
        }

        resp["status"] = "error";
        resp["message"] = $"parameter {parameter} not found (animator param or component field/property)";
        return resp;
    }
}