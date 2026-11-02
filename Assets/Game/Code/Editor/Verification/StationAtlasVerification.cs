using System;
using System.Reflection;
using RecycleKnight.Prototype;
using UnityEditor;
using UnityEngine;

// Runs inside an actual GUI event, including the empty-array state seen after reload.
public sealed class StationAtlasVerification : EditorWindow
{
    bool checkedAtlas;
    public static void Run()
    {
        var window=GetWindow<StationAtlasVerification>();
        window.checkedAtlas=false;window.Show();window.Repaint();
    }
    void OnGUI()
    {
        if(checkedAtlas)return;
        checkedAtlas=true;
        var result="PASS";
        try
        {
            var art=CraftingArt.Load();
            if(art==null||art.materials==null||art.components==null)
                throw new Exception("Station art references missing");
            foreach(var cache in new[]{"materialUV","componentUV"})
            foreach(int length in new[]{0,1,3})
            {
                typeof(CraftingArt).GetField(cache,BindingFlags.NonPublic|BindingFlags.Instance)
                    .SetValue(art,new Rect[length]);
                for(int i=0;i<4;i++)
                {
                    art.DrawMaterial(new Rect(i*50,0,48,48),i);
                    art.DrawComponent(new Rect(i*50,50,48,48),i);
                }
            }
        }
        catch(Exception error){result="FAIL: "+error;}
        System.IO.Directory.CreateDirectory("docs/reports/station-regression-2026-11-02");
        System.IO.File.WriteAllText("docs/reports/station-regression-2026-11-02/atlas-test.txt",result);
        Debug.Log("Station atlas verification: "+result);
    }
}
