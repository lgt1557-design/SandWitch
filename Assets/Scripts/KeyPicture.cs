using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

// 조리대에 그려 두고 따라 치는 그림 하나 (스테이지 기획서 4장 "그림 주문"). 게임 중에 안 바뀐다.
// 같은 그림은 늘 같은 순서로 친다: 낱말처럼 손이 외우게 하려고.
[Serializable]
public class KeyPicture
{
    [Tooltip("그림의 영어 이름. 번역표(GameText)의 name.으로 바꿔 보인다")]
    [SerializeField] private string displayName = "";
    [Tooltip("치는 순서대로 적은 키 글자. 이웃한 키로만 잇는다. 한 바퀴 돌아 닫히는 그림은 처음 키를 끝에 한 번 더 적는다")]
    [SerializeField] private string path = "";
    [Tooltip("다 치면 안이 칠해지는 그림")]
    [SerializeField] private bool filled;
    [Tooltip("다 치면 그린 자리에 뜨는 진짜 그림. 비우면 안을 칠하고 이름을 띄운다")]
    [SerializeField] private Sprite art;

    [NonSerialized] private List<Key> keys;

    public string DisplayName => displayName;
    public bool Filled => filled;
    public Sprite Art => art;
    public IReadOnlyList<Key> Keys => keys ??= path.Select(letter => TypingKeyLayout.AllKeys.First(key => TypingKeyLayout.Label(key)[0] == letter)).ToList();

    public KeyPicture(string displayName, string path, bool filled = false)
    {
        this.displayName = displayName;
        this.path = path;
        this.filled = filled;
    }
}
