using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RecycleKnight.Prototype
{
    // Cache scene-local services without retaining destroyed objects or missing late spawns.
    public static class SceneReferences
    {
        private static readonly Dictionary<(Scene,Type),Component> references=new Dictionary<(Scene,Type),Component>();
        private static readonly Dictionary<(Scene,Type),int> missingFrame=new Dictionary<(Scene,Type),int>();
        public static int SearchCount {get;private set;}

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            references.Clear();missingFrame.Clear();SearchCount=0;
            SceneManager.sceneUnloaded-=Unloaded;SceneManager.sceneUnloaded+=Unloaded;
        }
        private static void Unloaded(Scene scene)
        {
            references.Clear();missingFrame.Clear();
        }
        public static T Find<T>() where T:Component=>Find<T>(SceneManager.GetActiveScene());
        public static T Find<T>(Scene scene) where T:Component
        {
            var key=(scene,typeof(T));
            if(references.TryGetValue(key,out var cached)&&cached!=null&&cached.gameObject.scene==scene&&cached.gameObject.activeInHierarchy)
                return (T)cached;
            references.Remove(key);
            if(missingFrame.TryGetValue(key,out int frame)&&frame==Time.frameCount)return null;
            SearchCount++;
            foreach(var item in UnityEngine.Object.FindObjectsByType<T>())
                if(item.gameObject.scene==scene)
                {references[key]=item;missingFrame.Remove(key);return item;}
            missingFrame[key]=Time.frameCount;return null;
        }
        public static void Register(Component component)
        {
            if(component==null)return;
            var key=(component.gameObject.scene,component.GetType());
            references[key]=component;missingFrame.Remove(key);
        }
        public static void Invalidate(Scene scene)
        {
            // Registration can change interface/base-type results as well as exact types.
            references.Clear();missingFrame.Clear();
        }
    }
}
