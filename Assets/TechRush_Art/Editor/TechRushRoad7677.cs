using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
[InitializeOnLoad]
public static class TechRushRoad7677 {
 const string W=@"D:\techrush\ArtPipeline\";
 const string D=@"G:\My Drive\TechRush\Assets\3D_Assets\03_Present\03_02_RoadSidewalk\";
 const string P="Assets/TechRush_Art/";
 static TechRushRoad7677(){EditorApplication.update+=Check;}
 static void Check(){
 if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode||!File.Exists(W+"road7677.request"))return;
 File.Delete(W+"road7677.request");
 var log=new List<string>();try{Run(log);}catch(Exception e){log.Add("ERROR "+e);}
 File.WriteAllLines(W+"road7677_unity_qa.txt",log);
 }
 static string MP(int i)=>P+"Meshes/model_"+i+".fbx";
 static string TP(int i)=>P+"Textures/texture_"+i+".png";
 static string MA(int i)=>P+"Materials/material_"+i+".mat";
 static string PP(int i)=>P+"Prefabs/asset_"+i+".prefab";
 static void Copy(string src,string dst,List<string> created){
 if(!AssetDatabase.CopyAsset(src,dst))throw new Exception("Copy failed "+dst);created.Add(dst);
 }
 static void Run(List<string> log){
 var original=AssetDatabase.LoadAssetAtPath<GameObject>(PP(75));
 var om=original.GetComponentInChildren<MeshFilter>(true).sharedMesh;
 var omat=original.GetComponentInChildren<MeshRenderer>(true).sharedMaterial;
 var transforms=Enumerable.Range(0,SceneManager.sceneCount).Select(i=>SceneManager.GetSceneAt(i)).Where(s=>s.isLoaded).SelectMany(s=>s.GetRootGameObjects()).SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
 var matrices=transforms.Select(t=>t.localToWorldMatrix).ToArray();
 var created=new List<string>();
 foreach(int i in new[]{76,77}){
 foreach(var path in new[]{MP(i),TP(i),MA(i),PP(i)})if(File.Exists(path)||File.Exists(path+".meta"))throw new Exception("Already exists "+path);
 foreach(var path in new[]{D+"model_"+i+".fbx",D+"texture_"+i+".png"})if(!File.Exists(path))throw new Exception("Missing "+path);
 }
 try{
 foreach(int i in new[]{76,77}){
 Copy(MP(75),MP(i),created);File.Copy(D+"model_"+i+".fbx",MP(i),true);AssetDatabase.ImportAsset(MP(i),ImportAssetOptions.ForceUpdate|ImportAssetOptions.ForceSynchronousImport);
 Copy(TP(75),TP(i),created);File.Copy(D+"texture_"+i+".png",TP(i),true);AssetDatabase.ImportAsset(TP(i),ImportAssetOptions.ForceUpdate|ImportAssetOptions.ForceSynchronousImport);
 var ti=(TextureImporter)AssetImporter.GetAtPath(TP(i));var settings=ti.GetDefaultPlatformTextureSettings();settings.maxTextureSize=2048;settings.crunchedCompression=true;settings.textureCompression=TextureImporterCompression.Compressed;ti.SetPlatformTextureSettings(settings);ti.wrapMode=TextureWrapMode.Clamp;ti.SaveAndReimport();
 var model=AssetDatabase.LoadAssetAtPath<GameObject>(MP(i));var m=model.GetComponentInChildren<MeshFilter>(true).sharedMesh;
 var tx=AssetDatabase.LoadAssetAtPath<Texture2D>(TP(i));
 if(m==null||tx==null||!m.vertices.SequenceEqual(om.vertices)||!m.uv.SequenceEqual(om.uv)||!m.triangles.SequenceEqual(om.triangles)||!m.normals.SequenceEqual(om.normals)||m.bounds!=om.bounds)throw new Exception("Geometry/UV mismatch "+i);
 if(tx.width!=2048||tx.height!=2048||!ti.GetDefaultPlatformTextureSettings().crunchedCompression)throw new Exception("Texture settings "+i);
 var mat=new Material(omat){name="material_"+i,mainTexture=tx};AssetDatabase.CreateAsset(mat,MA(i));created.Add(MA(i));
 Copy(PP(75),PP(i),created);
 var root=PrefabUtility.LoadPrefabContents(PP(i));
 try{
 root.name="asset_"+i;root.GetComponentInChildren<MeshFilter>(true).sharedMesh=m;root.GetComponentInChildren<MeshRenderer>(true).sharedMaterial=mat;
 if(!PrefabUtility.SaveAsPrefabAsset(root,PP(i)))throw new Exception("Prefab save "+i);
 }finally{PrefabUtility.UnloadPrefabContents(root);}
 var pf=AssetDatabase.LoadAssetAtPath<GameObject>(PP(i));var pm=pf.GetComponentInChildren<MeshRenderer>(true).sharedMaterial;
 if(pf.GetComponentInChildren<MeshFilter>(true).sharedMesh!=m||pm.mainTexture!=tx||pm.shader.name!="Unlit/Texture"||pf.transform.localScale!=original.transform.localScale||pf.transform.localRotation!=original.transform.localRotation)throw new Exception("Prefab verification "+i);
 log.Add("OK "+i+" geometry normals UV identical; "+m.triangles.Length/3+" tris; size="+m.bounds.size.ToString("F5")+" texture="+tx.width+"x"+tx.height+" "+tx.format+" crunch="+ti.GetDefaultPlatformTextureSettings().crunchedCompression);
 }
 for(int j=0;j<transforms.Length;j++)if(transforms[j]==null||transforms[j].localToWorldMatrix!=matrices[j])throw new Exception("Scene transform changed");
 AssetDatabase.SaveAssets();
 log.Add("SUCCESS assets=2 unchangedSceneTransforms="+transforms.Length);
 }catch{foreach(var path in created.AsEnumerable().Reverse())AssetDatabase.DeleteAsset(path);throw;}
 }
}
