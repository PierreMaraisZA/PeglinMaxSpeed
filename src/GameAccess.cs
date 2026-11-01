using System;
using HarmonyLib;

namespace PeglinSpeedFix
{
    /// <summary>
    /// Looks up the game's private fields and methods without throwing. A game update can rename them; failing in a
    /// static field initializer would break the whole patch class on every call, so return null and warn instead.
    /// Patches that need the result check it in Prepare(), which makes Harmony skip them cleanly.
    /// </summary>
    internal static class GameAccess
    {
        internal static AccessTools.FieldRef<TOwner, TField> Field<TOwner, TField>(string name) where TOwner : class
        {
            try
            {
                if (AccessTools.Field(typeof(TOwner), name) != null)
                {
                    return AccessTools.FieldRefAccess<TOwner, TField>(name);
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning($"Couldn't read {typeof(TOwner).Name}.{name}: {e.Message}");
                return null;
            }
            Plugin.Log.LogWarning($"{typeof(TOwner).Name}.{name} wasn't found; the part of the mod that uses it is off.");
            return null;
        }

        /// <summary>A delegate for an instance method with no parameters, such as a MonoBehaviour's Update.</summary>
        internal static Action<TOwner> Method<TOwner>(string name)
        {
            try
            {
                var method = AccessTools.Method(typeof(TOwner), name, Type.EmptyTypes);
                if (method != null)
                {
                    return AccessTools.MethodDelegate<Action<TOwner>>(method);
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning($"Couldn't call {typeof(TOwner).Name}.{name}: {e.Message}");
                return null;
            }
            Plugin.Log.LogWarning($"{typeof(TOwner).Name}.{name} wasn't found; the part of the mod that uses it is off.");
            return null;
        }
    }
}
