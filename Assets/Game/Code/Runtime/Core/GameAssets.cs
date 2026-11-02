using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RecycleKnight.Prototype
{
    // Resource keys remain unchanged. Do not cache misses or stale Edit-mode imports.
    public static class GameAssets
    {
        private static readonly Dictionary<(Type,string),UnityEngine.Object> assets=new Dictionary<(Type,string),UnityEngine.Object>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            assets.Clear();
            SceneManager.sceneUnloaded-=Unloaded;SceneManager.sceneUnloaded+=Unloaded;
        }
        private static void Unloaded(Scene scene)=>assets.Clear();
        public static T Load<T>(string key) where T:UnityEngine.Object
        {
            if(!Application.isPlaying)return Resources.Load<T>(key);
            var cacheKey=(typeof(T),key);
            if(assets.TryGetValue(cacheKey,out var value)&&value!=null)return (T)value;
            var asset=Resources.Load<T>(key);
            if(asset!=null)assets[cacheKey]=asset;
            return asset;
        }
        public static void Clear()=>assets.Clear();
    }
}
