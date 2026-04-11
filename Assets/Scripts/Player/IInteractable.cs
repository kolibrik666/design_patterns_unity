using UnityEngine;

public interface IInteractable
{
    public GameObject gameObject { get; } 
    void OnInteract();
    void OnHold();
    void OnFocus();
    void OnLoseFocus();
}
