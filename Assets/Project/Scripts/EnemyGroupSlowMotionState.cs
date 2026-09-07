using UnityEngine;

[DisallowMultipleComponent]
public sealed class EnemyGroupSlowMotionState : MonoBehaviour
{
    bool _hasPlayedSlowMotion;

    // ÅŒã‚ÌŒQ‚ê‚©‚Ç‚¤‚©‚ğ”»’è‚·‚éƒtƒ‰ƒO
    public bool IsLastGroup { get; set; }

    // ƒJƒƒ‰‚ğó‚¯æ‚é‚½‚ß‚Ì•Ï”
    public GameObject ActionCamera { get; set; }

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
