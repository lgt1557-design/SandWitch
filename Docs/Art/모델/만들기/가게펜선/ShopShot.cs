// 가게가 Unity에서 어떻게 보이는지 찍는 코드. 게임에는 들어가지 않는다. 필요한 폴더만 복사한 임시 프로젝트의 Assets/Editor에 넣고 -batchmode -executeMethod Shot.Run
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.IO; using System.Linq;
public static class Shot {
  public static void Run(){
    EditorSceneManager.OpenScene("Assets/_Project/Scenes/Lunch.unity"); var cam=Object.FindObjectsByType<Camera>(FindObjectsInactive.Include,FindObjectsSortMode.None).First(c=>c.name=="Main Camera"); cam.enabled=true;
    foreach(var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).Where(r=>r.enabled)) foreach(var m in r.sharedMaterials) if(m==null||m.shader==null||m.shader.name.Contains("Error")) Debug.Log("CHK 빈 재질 "+r.name);
    foreach(var x in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).SelectMany(r=>r.sharedMaterials).Where(m=>m).Distinct()) Debug.Log("CHK "+x.name+" "+x.shader.name+" "+(x.mainTexture?x.mainTexture.name+" "+x.mainTexture.width:"-"));
    var clips=AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Art/Characters/Guests/Char_Guest_Farmer.fbx").OfType<AnimationClip>().ToArray(); int i=0;
    foreach(var (w,x,z,c,t) in new[]{("Farmer",-11.2f,-20.52f,"SitIdle",0f),("Lady",-14.2f,-20.52f,"SitIdle",0f),("Squirrel",-17.2f,-20.52f,"SitIdle",0f),("OldMan",-14.2f,-23.92f,"SitIdle",0f),("Mole",-11.2f,-23.92f,"SitIdle",0f),("Lady",-19.3f,-21f,"Walk",70f)}){
      var g=(GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<Object>($"Assets/_Project/Art/Characters/Guests/Guest_{w}.prefab")); clips.First(k=>k.name==c).SampleAnimation(g,.3f+.1f*i++); g.transform.SetPositionAndRotation(new Vector3(x,.05f,z),Quaternion.Euler(0,t,0)); }
    var rt=new RenderTexture(1920,1080,32){antiAliasing=4}; void Snap(string n){ cam.targetTexture=rt; cam.Render(); cam.Render(); RenderTexture.active=rt; var tx=new Texture2D(1920,1080,TextureFormat.RGB24,false); tx.ReadPixels(new Rect(0,0,1920,1080),0,0); File.WriteAllBytes(n+".png",tx.EncodeToPNG()); }
    Snap("game"); var p=cam.transform.position; cam.transform.position=p+cam.transform.forward*8+cam.transform.up*1.5f; Snap("near"); cam.transform.position=new Vector3(-17,9,-14); cam.transform.rotation=Quaternion.Euler(50,20,0); Snap("back"); Debug.Log("CHK done"); } }
