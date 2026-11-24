#if UNITY_EDITOR
using System;
using UnityEngine;

// Editor-only test host. Never present in saved scenes or player builds.
public sealed class Level03HomeMenuTestDriver : MonoBehaviour
{
    public Action Step;
    void Update() { Step?.Invoke(); }
}
#endif
