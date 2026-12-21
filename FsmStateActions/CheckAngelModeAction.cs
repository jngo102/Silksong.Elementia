using System;
using System.Collections.Generic;
using HutongGames.PlayMaker;
using UnityEngine.AddressableAssets;
using Object = UnityEngine.Object;

namespace Elementia;

[ActionCategory("Blue Angel")]
internal class CheckAngelModeAction : FsmStateAction
{
    public Dictionary<AngelMode, FsmEvent> modeEvents = new();

    [Tooltip("Repeat every frame. Useful if the variables are changing and you're waiting for a particular result.")]
    public bool everyFrame;
    
    public override void Reset()
    {
        modeEvents.Clear();
        everyFrame = false;
    }

    public override void OnEnter()
    {
        DoCheck();
        if (!everyFrame)
        {
            Finish();
        }
    }

    private void DoCheck()
    {
        var angelModeManager = Object.FindFirstObjectByType<AngelModeManager>();
        if (!angelModeManager)
        {
            throw new NullReferenceException($"Failed to check AngelModeManager's CurrentMode as it is {angelModeManager}.");
        }
        
        if (modeEvents.TryGetValue(angelModeManager.CurrentMode, out FsmEvent modeEvent))
        {
            Fsm.Event(modeEvent);
        }
        else
        {
            throw new InvalidKeyException($"Mode {angelModeManager.CurrentMode} is not mapped to any FsmEvent.");
        }   
    }
}
