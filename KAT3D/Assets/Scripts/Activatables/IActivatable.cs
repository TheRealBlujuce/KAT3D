using UnityEngine;

public interface IActivatable
{
    bool CanActivate { get; }
    void Activate();

}