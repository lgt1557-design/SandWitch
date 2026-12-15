using UnityEngine;
using UnityEngine.InputSystem;

// 손질 도구(행동) 하나: 가위, 씻기, 칼, 담기. 키 하나에 도구 하나. (기획서 4.5 손질 도구 기본 배치)
[CreateAssetMenu(fileName = "NewPrepTool", menuName = "Sandwich/Prep Tool")]
public class PrepTool : ScriptableObject
{
    [SerializeField] private string displayName;
    [Tooltip("키보드의 물리적 위치 기준")]
    [SerializeField] private Key key;

    public string DisplayName => displayName;
    public Key Key => key;
}
