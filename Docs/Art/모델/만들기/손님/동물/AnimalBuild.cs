// 동물 손님의 Unity 설정(재질, 프리팹)을 만들고 확인 그림을 찍은 코드. 게임에는 들어가지 않는다. 기본 손님의 파일과 동작(AC_Guest)은 읽기만 한다.
// ../GuestBuild.cs의 설명처럼 임시 프로젝트를 만든 뒤 Unity.exe -batchmode -quit -projectPath 임시프로젝트 -executeMethod AnimalBuild.Run
using System.Collections.Generic; using System.IO; using System.Linq; using UnityEditor; using UnityEngine;
public static class AnimalBuild {
  const string D="Assets/_Project/Art/Characters/Guests/"; static readonly string[] Who={"Squirrel","Mole"};
  static void Log(string s){ Debug.Log("CHK "+s); }
  static Material Mat(string w,string p)=>AssetDatabase.LoadAssetAtPath<Material>($"{D}Materials/M_Guest_{w}_{p}.mat");
  static T Load<T>(string f) where T:Object=>AssetDatabase.LoadAssetAtPath<T>(D+f);
  public static void Run(){
    foreach(var w in Who){
      foreach(var (part,tex) in new[]{("Body_1","Color_1"),("Face","Face_Normal")}){ var m=new Material(Mat("Farmer",part)); m.SetTexture("_BaseMap",Load<Texture2D>($"T_Guest_{w}_{tex}.png")); AssetDatabase.CreateAsset(m,$"{D}Materials/M_Guest_{w}_{part}.mat"); }
      var im=(ModelImporter)AssetImporter.GetAtPath($"{D}Char_Guest_{w}.fbx"); im.animationType=ModelImporterAnimationType.Generic; im.importAnimation=im.importCameras=im.importLights=false;
      im.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),$"M_Guest_{w}_Body"),Mat(w,"Body_1")); im.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),$"M_Guest_{w}_Face"),Mat(w,"Face")); im.SaveAndReimport();
      var go=(GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>($"Char_Guest_{w}.fbx")); go.name="Guest_"+w; if(!go.TryGetComponent(out Animator an)) an=go.AddComponent<Animator>(); an.runtimeAnimatorController=Load<RuntimeAnimatorController>("AC_Guest.controller"); an.applyRootMotion=false; PrefabUtility.SaveAsPrefabAsset(go,$"{D}Guest_{w}.prefab"); Object.DestroyImmediate(go); }
    AssetDatabase.SaveAssets();
    var clips=AssetDatabase.LoadAllAssetsAtPath(D+"Char_Guest_Farmer.fbx").OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__")).ToDictionary(c=>c.name);
    foreach(var w in Who){ var p=Load<GameObject>($"Guest_{w}.prefab"); var r=p.GetComponentInChildren<SkinnedMeshRenderer>(); int miss=0,all=0;
      foreach(var c in clips.Values) foreach(var b in AnimationUtility.GetCurveBindings(c)){ all++; if(AnimationUtility.GetAnimatedObject(p,b)==null) miss++; }
      Log($"{w} 삼각형 {r.sharedMesh.triangles.Length/3} 크기 {r.bounds.size} 재질 {string.Join(",",r.sharedMaterials.Select(m=>m.name+":"+m.mainTexture?.name+":"+m.shader.name))} 동작 {clips.Count} 곡선 {all} 못찾음 {miss} 컨트롤러 {p.GetComponent<Animator>().runtimeAnimatorController.name}"); }
    Shot(clips); }
  static void Shot(Dictionary<string,AnimationClip> clips){
    UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene);
    var l=new GameObject("L").AddComponent<Light>(); l.type=LightType.Directional; l.transform.rotation=Quaternion.Euler(50,-30,0); RenderSettings.sun=l;
    var g=GameObject.CreatePrimitive(PrimitiveType.Plane); g.transform.localScale=Vector3.one*5; var gm=new Material(Shader.Find("Universal Render Pipeline/Unlit")); gm.color=new Color(.8f,.65f,.45f); g.GetComponent<Renderer>().sharedMaterial=gm;
    void Put(string w,float x,float z,string clip,float t,string face,float turn=165){ var o=Object.Instantiate(Load<GameObject>($"Guest_{w}.prefab")); clips[clip].SampleAnimation(o,clips[clip].length*t); o.transform.SetPositionAndRotation(new Vector3(x,0,z),Quaternion.Euler(0,turn,0));
      var f=new Material(Mat(w,"Face")); f.mainTexture=Load<Texture2D>($"T_Guest_{w}_Face_{face}.png"); o.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterials=new[]{Mat(w,"Body_1"),f}; }
    string[] row={"Farmer","Squirrel","Lady","Mole","OldMan"}; for(int i=0;i<5;i++) Put(row[i],-2.4f+i*1.2f,2.1f,"Idle",0,"Normal");
    var acts=new[]{("Walk",.3f,"Normal"),("SitIdle",.3f,"Normal"),("SitEat",.2f,"Eat"),("StandUp",.6f,"Happy"),("Angry",.25f,"Angry")};
    for(int k=0;k<2;k++) for(int i=0;i<5;i++) Put(Who[k],-2.4f+i*1.2f,.4f-k*1.7f,acts[i].Item1,acts[i].Item2,acts[i].Item3);
    var cam=new GameObject("C").AddComponent<Camera>(); cam.fieldOfView=35; cam.transform.rotation=Quaternion.Euler(58,0,0); cam.transform.position=new Vector3(0,.4f,.5f)-cam.transform.forward*8f; cam.clearFlags=CameraClearFlags.SolidColor;
    var rt=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB); rt.antiAliasing=4; cam.targetTexture=rt; for(int k=0;k<3;k++) cam.Render(); RenderTexture.active=rt; var t2=new Texture2D(1920,1080,TextureFormat.RGB24,false); t2.ReadPixels(new Rect(0,0,1920,1080),0,0); File.WriteAllBytes("shot.png",t2.EncodeToPNG()); Log("shot"); }
}
