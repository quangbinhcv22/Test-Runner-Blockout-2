using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
[InitializeOnLoad]
public static class TechRushGoatUnlitTask {
    const string Work=@"D:\techrush\ArtPipeline\";
    static TechRushGoatUnlitTask(){EditorApplication.update+=Check;}
    static void Check(){
        if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode||!File.Exists(Work+"goat_unlit.request"))return;
        File.Delete(Work+"goat_unlit.request");
        var log=new List<string>();
        try {
            var scene=SceneManager.GetActiveScene();
            if(scene.name!="Test")throw new Exception("Active scene is "+scene.name);
            var roots=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).Where(t=>t.name=="goat_master" || (PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject)!=null && AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject)).EndsWith("/goat_master.fbx") && t.GetComponentInChildren<SkinnedMeshRenderer>(true)!=null)).ToArray();
            var goat=roots.FirstOrDefault(t=>t.name=="goat_master") ?? roots.FirstOrDefault();
            if(goat==null)throw new Exception("Goat not found");
            var renderers=goat.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            log.Add("Goat="+goat.name+" renderers="+renderers.Length);
            var shader=Shader.Find("Unlit/Texture");
            if(shader==null)throw new Exception("Unlit missing");
            var mats=new Dictionary<string,Material>();
            foreach(var part in new[]{"body","head"}){
                var paths=AssetDatabase.FindAssets(part+"_M_Base_color t:Material").Select(AssetDatabase.GUIDToAssetPath).Where(p=>p.EndsWith("/texture/"+part+"_M_Base_color.mat") && p.Contains("TechRush")).ToArray();
                if(paths.Length!=1)throw new Exception("Material count "+part+" "+paths.Length);
                var mat=AssetDatabase.LoadAssetAtPath<Material>(paths[0]);
                var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(Path.ChangeExtension(paths[0],".png"));
                if(tex==null)throw new Exception("Missing texture "+part);
                mats[part]=mat;
                var b=Path.Combine(Work,"GoatMaterialsBeforeUnlit");
                Directory.CreateDirectory(b);
                if(!File.Exists(Path.Combine(b,Path.GetFileName(paths[0]))))File.Copy(paths[0],Path.Combine(b,Path.GetFileName(paths[0])));
                Undo.RecordObject(mat,"Goat Unlit");
                mat.shader=shader;
                mat.mainTexture=tex;
                EditorUtility.SetDirty(mat);
                log.Add(mat.name+" "+mat.shader.name+" "+mat.mainTexture.name);
            }
            foreach(var r in renderers){
                var arr=r.sharedMaterials;
                var next=arr.ToArray();
                for(int i=0;i<arr.Length;i++){
                    var n=arr[i]==null?"":arr[i].name.ToLowerInvariant();
                    var part=n.Contains("body")?"body":n.Contains("head")?"head":r.name.ToLowerInvariant().Contains("body")?"body":"head";
                    next[i]=mats[part];
                }
                if(!arr.SequenceEqual(next)){
                    Undo.RecordObject(r,"Goat Unlit Materials");
                    r.sharedMaterials=next;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(r);
                }
                log.Add("Renderer "+r.name+" => "+string.Join(",",r.sharedMaterials.Select(m=>m.name+" ("+m.shader.name+")")));
            }
            AssetDatabase.SaveAssets();
            log.Add("SUCCESS; scene dirty="+scene.isDirty+"; scene not saved automatically");
        }catch(Exception e){log.Add("ERROR "+e);}
        File.WriteAllLines(Work+"goat_unlit_report.txt",log);
    }
}
