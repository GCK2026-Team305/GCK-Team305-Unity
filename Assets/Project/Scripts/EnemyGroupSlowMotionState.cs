using UnityEngine;

[DisallowMultipleComponent]
public sealed class EnemyGroupSlowMotionState : MonoBehaviour
{
    bool _hasPlayedSlowMotion;

    public bool TryBeginSlowMotion()
    {
        if (_hasPlayedSlowMotion)
        {
            return false;
        }

        _hasPlayedSlowMotion = true;
        return true;
    }
}
