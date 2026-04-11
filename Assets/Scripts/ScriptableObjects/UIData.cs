using UnityEngine;
using UnityEngine.UI;

[CreateAssetMenu(fileName = "UIData", menuName = "ScriptableObjects/UIData", order = 1)]
public class UIData : ScriptableObject
{
    [Header("Interaction Resources")]
    [SerializeField] private Sprite _dot;
    [SerializeField] private Sprite _canInteractDot;
    [SerializeField] private Sprite _wrenchDot;
    [SerializeField] private Sprite _handDot;
    
    public Sprite Dot => _dot;
    public Sprite CanInteractDot => _canInteractDot;
    public Sprite WrenchDot => _wrenchDot;
    public Sprite HandDot => _handDot;
}
