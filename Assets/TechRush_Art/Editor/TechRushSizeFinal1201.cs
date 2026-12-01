using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
[InitializeOnLoad]
public static class TechRushSizeFinal1201 {
 const string W=@"D:\techrush\ArtPipeline\";
 const string Art="Assets/TechRush_Art/";
 static TechRushSizeFinal1201(){EditorApplication.update+=Check;}
 class Tot {
 public int models,meshes,textures; public long modelBytes,meshBufferBytes,texStorage,texRuntime,texSource;public HashSet<int> meshIDs=new HashSet<int>(),texIDs=new HashSet<int>();
 public string Format(string label){return label+" models="+models+" meshes="+meshes+" modelBytes="+modelBytes+" meshBufferBytes="+meshBufferBytes+" textures="+textures+" texStorage="+texStorage+" texRuntime="+texRuntime+" texSource="+texSource+" combined="+(modelBytes+texStorage);}
 }
 static void Check(){
 if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode||!File.Exists(W+"sizefinal1201.request"))return;
 File.Delete(W+"sizefinal1201.request");
 var log=new List<string>();
 try{
 var util=typeof(Editor).Assembly.GetType("UnityEditor.TextureUtil");
 var methods=util.GetMethods(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static);
 var storage=methods.First(x=>x.Name=="GetStorageMemorySizeLong"&&x.GetParameters().Length==1);
 var runtime=methods.First(x=>x.Name=="GetRuntimeMemorySizeLong"&&x.GetParameters().Length==1);
 var art=new Tot();var all=new Tot();
 var paths=AssetDatabase.GetAllAssetPaths().Where(x=>x.StartsWith("Assets/")&&File.Exists(x)).ToArray();
 foreach(var path in paths){
 var imp=AssetImporter.GetAtPath(path);
 bool model=imp is ModelImporter;
 bool tex=imp is TextureImporter;
 bool nativeMesh=path.EndsWith(".asset",StringComparison.OrdinalIgnoreCase)&&AssetDatabase.GetMainAssetTypeAtPath(path)==typeof(Mesh);
 if(!model&&!tex&&!nativeMesh)continue;
 var objs=AssetDatabase.LoadAllAssetsAtPath(path);
 var fileBytes=new FileInfo(path).Length;
 var scopes=new List<Tot>{all};if(path.StartsWith(Art+"Meshes/")||path.StartsWith(Art+"Textures/"))scopes.Add(art);
 foreach(var t in scopes){
 if(model||nativeMesh){t.models++;t.modelBytes+=fileBytes;}
 if(tex)t.texSource+=fileBytes;
 foreach(var obj in objs){
 if(obj is Mesh m&&t.meshIDs.Add(m.GetInstanceID())){
 t.meshes++;long size=0;
 for(int k=0;k<m.vertexBufferCount;k++)size+=(long)m.vertexCount*m.GetVertexBufferStride(k);
 long indices=0;for(int k=0;k<m.subMeshCount;k++)indices+=m.GetIndexCount(k);
 size+=indices*(m.indexFormat==IndexFormat.UInt32?4:2);t.meshBufferBytes+=size;
 }
 if(obj is Texture2D tx&&t.texIDs.Add(tx.GetInstanceID())){
 t.textures++;t.texStorage+=Convert.ToInt64(storage.Invoke(null,new object[]{tx}));
 t.texRuntime+=Convert.ToInt64(runtime.Invoke(null,new object[]{tx}));
 }
 }
 }
 if(path.StartsWith(Art+"Textures/")&&tex){
 var ti=(TextureImporter)imp;var tx=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
 log.Add("TEX "+path+" storage="+Convert.ToInt64(storage.Invoke(null,new object[]{tx}))+" crunch="+ti.GetDefaultPlatformTextureSettings().crunchedCompression+" size="+tx.width+"x"+tx.height+" format="+tx.format);
 }
 }
 log.Add(art.Format("ART"));log.Add(all.Format("PROJECT"));log.Add("TARGET "+EditorUserBuildSettings.activeBuildTarget);
 }catch(Exception e){log.Add("ERROR "+e);}
 File.WriteAllLines(W+"sizefinal1201_report.txt",log);
 }
}
