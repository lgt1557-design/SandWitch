// 바 테이블이 Unity에서 어떻게 보이는지 찍는 코드. 게임에는 들어가지 않는다. 쓰는 방법은 가게펜선/ShopShot.cs와 같다 (-executeMethod BarShot.Run)
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.IO; using System.Linq;
public static class BarShot {
  public static void Run(){
    EditorSceneManager.OpenScene("Assets/_Project/Scenes/Lunch.unity"); var cam=Object.FindObjectsByType<Camera>(FindObjectsInactive.Include,FindObjectsSortMode.None).First(c=>c.name=="Main Camera"); cam.enabled=true;
    var bar=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Env/Shop/Prop_Bar.fbx")); bar.transform.position=new Vector3(-13.7f,0,-16.31f);
    var br=bar.GetComponentInChildren<Renderer>(); Debug.Log($"CHK 바 {br.bounds.min:F2} {br.bounds.max:F2} {br.sharedMaterial.name} {br.sharedMaterial.shader.name} {br.sharedMaterial.mainTexture.name} {br.sharedMaterial.mainTexture.width}");
    foreach(var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude,FindObjectsSortMode.None)){
      if(r.name=="Pickup"||r.name=="Floor_Kitchen") Debug.Log($"CHK {r.name} 부모 {r.transform.parent.name} {r.bounds.min:F2} {r.bounds.max:F2} {r.sharedMaterial.name} 충돌 {r.GetComponent<Collider>()}");
      if(r.name=="Pickup"||r.name=="Wall_Front"||r.name=="Signs"||r.name.Contains("PackTable")){ r.enabled=false; Debug.Log("CHK 숨김 "+r.name); } }
    foreach(var c in Object.FindObjectsByType<Collider>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).Where(c=>c.bounds.Intersects(br.bounds)&&c.bounds.max.y>.2f)) Debug.Log($"CHK 바와 겹치는 충돌 {c.name} {c.bounds.min:F2} {c.bounds.max:F2}");
    var clips=AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Art/Characters/Guests/Char_Guest_Farmer.fbx").OfType<AnimationClip>().ToArray(); int i=0;
    foreach(var (w,x,z) in new[]{("Farmer",-11.2f,-18.88f),("Squirrel",-14.2f,-18.88f),("Mole",-17.2f,-18.88f),("OldMan",-17.2f,-22.28f)}){
      var g=(GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<Object>($"Assets/_Project/Art/Characters/Guests/Guest_{w}.prefab")); clips.First(k=>k.name=="SitIdle").SampleAnimation(g,.3f+.1f*i++); g.transform.SetPositionAndRotation(new Vector3(x,.05f,z),Quaternion.Euler(0,180,0)); }
    var rt=new RenderTexture(1920,1080,32){antiAliasing=4}; void Snap(string n,Vector3 p,Vector3 e){ cam.fieldOfView=35; cam.transform.SetPositionAndRotation(p,Quaternion.Euler(e)); cam.targetTexture=rt; cam.Render(); cam.Render(); RenderTexture.active=rt; var tx=new Texture2D(1920,1080,TextureFormat.RGB24,false); tx.ReadPixels(new Rect(0,0,1920,1080),0,0); File.WriteAllBytes(n+".png",tx.EncodeToPNG()); }
    var gp=new Vector3(-14,15,-29.5f); var ge=new Vector3(55,0,0);
    Snap("bar_game",gp,ge); Snap("bar_front",new Vector3(-10.5f,3.6f,-21.5f),new Vector3(25,-25,0)); Snap("bar_back",new Vector3(-11.5f,3.8f,-12.2f),new Vector3(35,205,0));
    foreach(var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).Where(l=>l.type==LightType.Directional)){ Debug.Log("CHK 빛 "+l.name+l.transform.eulerAngles); l.transform.Rotate(0,180,0,Space.World); } Snap("bar_game_light",gp,ge);
    Debug.Log("CHK done"); } }
