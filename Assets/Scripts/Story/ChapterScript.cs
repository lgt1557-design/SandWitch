using System.Collections.Generic;
using UnityEngine;

// 한 장의 사건 순서표. 위에서부터 차례대로 쓴다. 새 장 = 새 에셋 + 새 .yarn 파일. (기획서 3.0)
[CreateAssetMenu(fileName = "Chapter", menuName = "Sandwich/Story/Chapter")]
public class ChapterScript : ScriptableObject
{
    [SerializeField] private List<StoryBeat> beats = new List<StoryBeat>();

    public IReadOnlyList<StoryBeat> Beats => beats;
}
