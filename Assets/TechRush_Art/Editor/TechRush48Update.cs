using UnityEngine;
using UnityEditor;
using System;
using System.IO;
using System.Linq;
[InitializeOnLoad]
public static class TechRush48Update {
 const string W=@"D:\techrush\ArtPipeline\";
 const string P="Assets/TechRush_Art/";
 static TechRush48Update(){EditorApplication.update+=Check;}
 static void Check(){
 if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode||!File.Exists(W+"update48.request"))return;
 File.Delete(W+"update48.request");
 try{
  var path=P+"Meshes/model_48.fbx";
  AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate|ImportAssetOptions.ForceSynchronousImport);
  var p=AssetDatabase.LoadAssetAtPath<GameObject>(P+"Prefabs/asset_48.prefab");
  var f=p.GetComponent<MeshFilter>();
  var r=p.GetComponent<MeshRenderer>();
  var m=f.sharedMesh;
  if(m==null||AssetDatabase.GetAssetPath(m)!=path){
   var src=AssetDatabase.LoadAssetAtPath<GameObject>(path);
   var mesh=src.GetComponentInChildren<MeshFilter>().sharedMesh;
   var root=PrefabUtility.LoadPrefabContents(P+"Prefabs/asset_48.prefab");
   try {root.GetComponent<MeshFilter>().sharedMesh=mesh; PrefabUtility.SaveAsPrefabAsset(root,P+"Prefabs/asset_48.prefab");}
   finally{PrefabUtility.UnloadPrefabContents(root);}
   p=AssetDatabase.LoadAssetAtPath<GameObject>(P+"Prefabs/asset_48.prefab");
   m=p.GetComponent<MeshFilter>().sharedMesh;
   r=p.GetComponent<MeshRenderer>();
  }
  if(m==null||r.sharedMaterial==null||r.sharedMaterial.mainTexture==null)throw new Exception("Missing mesh/material/texture");
  var b=m.bounds;
  File.WriteAllText(W+"update48_report.txt","OK mesh="+m.name+" verts="+m.vertexCount+" triangles="+(m.triangles.Length/3)+" boundsMin="+b.min.ToString("F6")+" boundsMax="+b.max.ToString("F6")+" material="+r.sharedMaterial.name+" shader="+r.sharedMaterial.shader.name+" texture="+r.sharedMaterial.mainTexture.name+" meshPath="+AssetDatabase.GetAssetPath(m)+" prefabGUID="+AssetDatabase.AssetPathToGUID(P+"Prefabs/asset_48.prefab"));
 }catch(Exception e){File.WriteAllText(W+"update48_report.txt","ERROR "+e);}
 }
}

