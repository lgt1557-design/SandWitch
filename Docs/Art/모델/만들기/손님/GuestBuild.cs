// 손님의 Unity 설정(재질, 동작 연결, 프리팹)을 한 번에 만들고 확인 그림을 찍은 코드. 게임에는 들어가지 않는다.
// 빈 임시 프로젝트에 Characters/Hare, Characters/Guests(FBX와 그림), Shaders/ToonCharacter, Assets/Settings를 복사하고 Assets/Editor에 이 파일을 넣은 뒤
// Unity.exe -batchmode -quit -projectPath 임시프로젝트 -executeMethod GuestBuild.Run
using System.IO; using System.Linq; using UnityEditor; using UnityEditor.Animations; using UnityEngine;
public static class GuestBuild {
  const string D="Assets/_Project/Art/Characters/Guests/"; static readonly string[] Who={"Farmer","Lady","OldMan"}; static readonly string[] Loop={"Idle","Walk","SitIdle","SitEat","Angry"};
  static void Log(string s){ Debug.Log("CHK "+s); }
  public static void Run(){
    var hare=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Characters/Hare/Materials/M_Hare_Body.mat"); Directory.CreateDirectory(D+"Materials"); AssetDatabase.Refresh();
    foreach(var w in Who){
      foreach(var part in new[]{"Color_1","Color_2","Color_3","Face_Normal"}){
        bool face=part=="Face_Normal"; var m=new Material(hare); m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>($"{D}T_Guest_{w}_{part}.png")); m.SetColor("_BaseColor",Color.white); m.SetColor("_BackColor",new Color(0,0,0,0)); m.SetFloat("_ShadeEdge",.1f);
        AssetDatabase.CreateAsset(m,$"{D}Materials/M_Guest_{w}_{(face?"Face":"Body_"+part.Substring(6))}.mat"); }
      var im=(ModelImporter)AssetImporter.GetAtPath($"{D}Char_Guest_{w}.fbx"); im.animationType=ModelImporterAnimationType.Generic; im.animationCompression=ModelImporterAnimationCompression.Off; im.importAnimation=w=="Farmer"; im.importCameras=im.importLights=false;
      im.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),$"M_Guest_{w}_Body"),Mat(w,"Body_1")); im.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),$"M_Guest_{w}_Face"),Mat(w,"Face"));
      if(w=="Farmer"){ var c=im.defaultClipAnimations; foreach(var x in c){ Log("take "+x.takeName+" "+x.firstFrame+"-"+x.lastFrame); x.name=x.takeName.Split('|').Last(); x.loopTime=Loop.Contains(x.name); } im.clipAnimations=c; }
      im.SaveAndReimport(); }
    var clips=AssetDatabase.LoadAllAssetsAtPath(D+"Char_Guest_Farmer.fbx").OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__")).ToDictionary(c=>c.name);
    var ac=AnimatorController.CreateAnimatorControllerAtPath(D+"AC_Guest.controller"); var sm=ac.layers[0].stateMachine; var st=new System.Collections.Generic.Dictionary<string,AnimatorState>(); int i=0;
    foreach(var n in new[]{"Idle","Walk","SitDown","SitIdle","SitEat","StandUp","Angry"}){ var s=sm.AddState(n,new Vector3(300+(i%2)*240,i/2*70)); s.motion=clips[n]; st[n]=s; i++; } sm.defaultState=st["Idle"];
    foreach(var (a,b) in new[]{("SitDown","SitIdle"),("StandUp","Idle")}){ var t=st[a].AddTransition(st[b]); t.hasExitTime=true; t.exitTime=1; t.hasFixedDuration=true; t.duration=.1f; }
    foreach(var w in Who){ var go=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{D}Char_Guest_{w}.fbx")); go.name="Guest_"+w; if(!go.TryGetComponent(out Animator an)) an=go.AddComponent<Animator>(); an.runtimeAnimatorController=ac; an.applyRootMotion=false; PrefabUtility.SaveAsPrefabAsset(go,$"{D}Guest_{w}.prefab"); Object.DestroyImmediate(go); }
    AssetDatabase.SaveAssets(); Check(clips); Shot(clips); }
  static Material Mat(string w,string p)=>AssetDatabase.LoadAssetAtPath<Material>($"{D}Materials/M_Guest_{w}_{p}.mat");
  static void Check(System.Collections.Generic.Dictionary<string,AnimationClip> clips){
    foreach(var c in clips.Values) Log($"clip {c.name} {c.length:F2}s loop={c.isLooping} fps={c.frameRate}");
    foreach(var w in Who){ var p=AssetDatabase.LoadAssetAtPath<GameObject>($"{D}Guest_{w}.prefab"); var r=p.GetComponentInChildren<SkinnedMeshRenderer>(); int miss=0,all=0;
      foreach(var c in clips.Values) foreach(var b in AnimationUtility.GetCurveBindings(c)){ all++; if(AnimationUtility.GetAnimatedObject(p,b)==null){ if(miss++<3) Log("없는 길 "+w+" "+b.path+" "+b.propertyName); } }
      Log($"{w} 삼각형 {r.sharedMesh.triangles.Length/3} 크기 {r.bounds.size} 재질 {string.Join(",",r.sharedMaterials.Select(m=>m.name+":"+m.mainTexture?.name))} 곡선 {all} 못찾음 {miss}"); } }
  static void Shot(System.Collections.Generic.Dictionary<string,AnimationClip> clips){
    UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene);
    var l=new GameObject("L").AddComponent<Light>(); l.type=LightType.Directional; l.transform.rotation=Quaternion.Euler(50,-30,0); RenderSettings.sun=l;
    var g=GameObject.CreatePrimitive(PrimitiveType.Plane); g.transform.localScale=Vector3.one*5; var gm=new Material(Shader.Find("Universal Render Pipeline/Unlit")); gm.color=new Color(.8f,.65f,.45f); g.GetComponent<Renderer>().sharedMaterial=gm;
    void Put(string path,float x,float z,string clip,float t,int color=1,string face="Normal"){ var o=(GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path)); o.transform.SetPositionAndRotation(new Vector3(x,0,z),Quaternion.Euler(0,180,0)); if(clip==null) return; clips[clip].SampleAnimation(o,clips[clip].length*t); o.transform.SetPositionAndRotation(new Vector3(x,0,z),Quaternion.Euler(0,160,0));
      var w=o.name.Replace("Guest_","").Replace("(Clone)",""); var r=o.GetComponentInChildren<SkinnedMeshRenderer>(); var f=new Material(Mat(w,"Face")); f.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>($"{D}T_Guest_{w}_Face_{face}.png"); r.sharedMaterials=new[]{Mat(w,"Body_"+color),f}; }
    for(int i=0;i<3;i++) for(int j=0;j<3;j++) Put($"{D}Guest_{Who[i]}.prefab",-4+(i*3+j),1.3f,"Idle",0,j+1);
    string[] cs={"Walk","Walk","SitDown","SitIdle","SitEat","StandUp","Angry","Angry"}; float[] ts={.0f,.4f,.3f,.3f,.2f,.6f,.1f,.25f}; string[] fs={"Normal","Normal","Normal","Normal","Eat","Happy","Angry","Angry"};
    for(int i=0;i<8;i++) Put($"{D}Guest_{Who[i%3]}.prefab",-4+i,-.6f,cs[i],ts[i],1,fs[i]); Put("Assets/_Project/Art/Characters/Hare/Char_Hare.fbx",4,-.6f,null,0);
    var cam=new GameObject("C").AddComponent<Camera>(); cam.fieldOfView=35; cam.transform.rotation=Quaternion.Euler(58,0,0); cam.transform.position=new Vector3(0,.4f,.3f)-cam.transform.forward*8.5f; cam.clearFlags=CameraClearFlags.SolidColor;
    var rt=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB); rt.antiAliasing=4; cam.targetTexture=rt; for(int k=0;k<3;k++) cam.Render(); RenderTexture.active=rt; var t2=new Texture2D(1920,1080,TextureFormat.RGB24,false); t2.ReadPixels(new Rect(0,0,1920,1080),0,0); File.WriteAllBytes("shot.png",t2.EncodeToPNG()); Log("shot"); }
}
