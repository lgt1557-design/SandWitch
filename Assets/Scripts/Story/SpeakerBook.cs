using UnityEngine;

// 등장인물 명단. 대화창과 안내 카드가 같은 명단을 읽는다.
[CreateAssetMenu(menuName = "SandWitch/Story/Speaker Book", fileName = "SpeakerBook")]
public class SpeakerBook : ScriptableObject
{
    [SerializeField] private SpeakerData[] speakers;

    // 명단에 없으면 null. 그래도 대사는 나온다(이름표만 보이고 초상화는 그대로).
    public SpeakerData Find(string yarnName)
    {
        if (string.IsNullOrEmpty(yarnName))
            return null;
        foreach (SpeakerData speaker in speakers)
            if (speaker != null && speaker.YarnName == yarnName)
                return speaker;
        return null;
    }
}
