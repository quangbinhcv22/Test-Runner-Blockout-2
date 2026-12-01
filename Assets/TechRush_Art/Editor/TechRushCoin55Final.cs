using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using System;
using System.IO;
using System.Linq;
[InitializeOnLoad]
public static class TechRushCoin55Final {
 const string W=@"D:\techrush\ArtPipeline\";
 const string P="Assets/TechRush_Art/";
 static TechRushCoin55Final(){EditorApplication.update+=Check;}
 static void Check(){
 if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode||!File.Exists(W+"coin55_final.request"))return;
 File.Delete(W+"coin55_final.request");
 try{Run();}catch(Exception e){File.WriteAllText(W+"coin55_unity_qa.txt","ERROR "+e);}
 }
 static void Run(){
 var sc=SceneManager.GetActiveScene();
 var transforms=sc.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
 var matrices=transforms.Select(t=>t.localToWorldMatrix).ToArray();
 string mesh=P+"Meshes/model_55.fbx",tex=P+"Textures/texture_55.png",mat=P+"Materials/material_55.mat",pref=P+"Prefabs/asset_55.prefab";
 if(new[]{mesh,tex,mat,pref}.Any(File.Exists))throw new Exception("Asset 75 already exists");
 try{
 File.Copy(W+"Coin55Stage/model_55_maya.fbx",mesh);File.Copy(W+"Coin55Stage/texture_55.png",tex);
 AssetDatabase.ImportAsset(tex,ImportAssetOptions.ForceSynchronousImport);
 var ti=(TextureImporter)AssetImporter.GetAtPath(tex);
 var settings=ti.GetDefaultPlatformTextureSettings();
 settings.maxTextureSize=2048;settings.textureCompression=TextureImporterCompression.Compressed;settings.crunchedCompression=true;settings.compressionQuality=50;
 ti.SetPlatformTextureSettings(settings);ti.wrapMode=TextureWrapMode.Clamp;ti.SaveAndReimport();
 AssetDatabase.ImportAsset(mesh,ImportAssetOptions.ForceSynchronousImport);
 var model=AssetDatabase.LoadAssetAtPath<GameObject>(mesh);
 var m=model.GetComponentInChildren<MeshFilter>().sharedMesh;
 var tx=AssetDatabase.LoadAssetAtPath<Texture2D>(tex);
 var shader=Shader.Find("Unlit/Texture");
 if(shader==null||m==null||tx==null)throw new Exception("Import failed");
 var material=new Material(shader){mainTexture=tx};AssetDatabase.CreateAsset(material,mat);
 var go=new GameObject("asset_55");
 try{go.AddComponent<MeshFilter>().sharedMesh=m;go.AddComponent<MeshRenderer>().sharedMaterial=material;
 var saved=PrefabUtility.SaveAsPrefabAsset(go,pref);if(saved==null)throw new Exception("Prefab failed");
 }finally{UnityEngine.Object.DestroyImmediate(go);}
 var b=m.bounds;
 if((b.size-new Vector3(0.9765451f,0.9549418f,0.12f)).magnitude>.001f||Mathf.Abs(b.min.y)>.001f||m.triangles.Length!=1200||tx.width!=2048||tx.height!=2048)throw new Exception("Geometry or texture mismatch "+b);
 var pf=AssetDatabase.LoadAssetAtPath<GameObject>(pref);
 if(pf.GetComponent<MeshFilter>().sharedMesh!=m||pf.GetComponent<MeshRenderer>().sharedMaterial.mainTexture!=tx||pf.transform.localScale!=Vector3.one||pf.transform.localRotation!=Quaternion.identity)throw new Exception("Prefab validation failed");
 for(int i=0;i<transforms.Length;i++)if(transforms[i].localToWorldMatrix!=matrices[i])throw new Exception("Existing scene transform changed");
 AssetDatabase.SaveAssets();
 File.WriteAllText(W+"coin55_unity_qa.txt","SUCCESS prefab="+pref+" size="+b.size.ToString("F5")+" tris="+m.triangles.Length/3+" tex="+tx.width+"x"+tx.height+" format="+tx.format+" crunch="+ti.GetDefaultPlatformTextureSettings().crunchedCompression+" unchangedSceneTransforms="+transforms.Length);
 }catch{foreach(var p in new[]{pref,mat,mesh,tex})if(File.Exists(p))AssetDatabase.DeleteAsset(p);throw;}
 }
}
