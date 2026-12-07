using UnityEngine;

public interface IFocusable
{
    Transform FocusPoint { get; }
    void Focus();
    void Unfocus();
}
