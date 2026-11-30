using UnityEngine;
using UnityEditor;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine.Rendering;

[InitializeOnLoad]
public static class TechRushDaily1129Builder
{
    const string Root = "Assets/TechRush_Art";
    const string Request = @"D:\techrush\ArtPipeline\daily1129_unity.request";
    const string Report = @"D:\techrush\ArtPipeline\daily1129_unity_report.txt";
    static TechRushDaily1129Builder() { EditorApplication.update += CheckRequest; }
    static void CheckRequest() {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(Request)) return;
        File.Delete(Request);
        Build();
    }
    
    public static void Build() {
        var log = new List<string>();
        try {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var shader = GraphicsSettings.currentRenderPipeline == null ? Shader.Find("Unlit/Texture") : Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) throw new Exception("Required Unlit shader is not available.");
            log.Add("Shader="+shader.name);
            var files = Directory.GetFiles(Root+"/Meshes","model_*.fbx").Where(p=>new[]{"model_64","model_65","model_69","model_70","model_71","model_72","model_73","model_74"}.Contains(Path.GetFileNameWithoutExtension(p))).OrderBy(p=>p).ToArray();
            foreach(var file in files) {
                var path = file.Replace('\\','/');
                string id = Path.GetFileNameWithoutExtension(path).Substring(6);
                try {
                    var texPaths = Directory.GetFiles(Root+"/Textures","texture_"+id+".*").Where(p=>!p.EndsWith(".meta")).ToArray();
                    if(texPaths.Length!=1) throw new Exception("Texture count="+texPaths.Length);
                    var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPaths[0].Replace('\\','/'));
                    if(tex==null) throw new Exception("Texture import failed");
                    string mp=Root+"/Materials/material_"+id+".mat";
                    var mat=AssetDatabase.LoadAssetAtPath<Material>(mp);
                    if(mat==null) {mat=new Material(shader); AssetDatabase.CreateAsset(mat,mp);}
                    mat.shader=shader;
                    if(mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap",tex);
                    else mat.SetTexture("_MainTex",tex);
                    if(mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor",Color.white);
                    if(mat.HasProperty("_Color")) mat.SetColor("_Color",Color.white);
                    EditorUtility.SetDirty(mat);
                    var model=AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if(model==null) throw new Exception("Model import failed");
                    var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                    if(importer!=null) {
                        foreach(var src in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Material>()) {
                            if(AssetDatabase.GetAssetPath(src)==path) importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),src.name),mat);
                        }
                        importer.SaveAndReimport();
                        model=AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    }
                    var instance=(GameObject)PrefabUtility.InstantiatePrefab(model);
                    try {
                        instance.name="asset_"+id;
                        instance.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
                        instance.transform.localScale=Vector3.one;
                        var renderers=instance.GetComponentsInChildren<Renderer>(true);
                        if(renderers.Length==0) throw new Exception("No renderers");
                        foreach(var r in renderers) {
                            var mats=r.sharedMaterials;
                            for(int i=0;i<mats.Length;i++) mats[i]=mat;
                            r.sharedMaterials=mats;
                        }
                        string pp=Root+"/Prefabs/asset_"+id+".prefab";
                        bool success;
                        PrefabUtility.SaveAsPrefabAsset(instance,pp,out success);
                        if(!success) throw new Exception("Prefab save failed");
                        var b=renderers[0].bounds;
                        foreach(var r in renderers) b.Encapsulate(r.bounds);
                        log.Add("OK "+id+" size="+b.size.ToString("F4")+" bottom="+b.min.y.ToString("F5")+" centerXZ="+b.center.x.ToString("F5")+","+b.center.z.ToString("F5"));
                    } finally { UnityEngine.Object.DestroyImmediate(instance); }
                } catch(Exception e) { log.Add("ERROR "+id+" "+e); }
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            log.Add("TOTAL "+files.Length+" SUCCESS "+log.Count(x=>x.StartsWith("OK ")));
        } catch(Exception e) { log.Add("FATAL "+e); }
        finally { File.WriteAllLines(Report,log); Debug.Log("TechRush Art: "+string.Join("\n",log)); }
    }
}
