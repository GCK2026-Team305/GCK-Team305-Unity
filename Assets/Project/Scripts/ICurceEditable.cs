using UnityEngine;

public interface ICurceEditable
{
    float minLimitX { get; }
    float maxLimitX { get; }
    float minLimitY { get; }
    float maxLimitY { get; }
    AnimationCurve curve { get; set; }
    Object curveOwner { get; }
}
