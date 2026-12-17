using System.Collections.Generic;
using HutongGames.PlayMaker;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace Elementia;

[ActionCategory("Blue Angel")]
internal class CheckAngelModeAction : FsmStateAction
{
    public Dictionary<AngelMode, FsmEvent> modeEvents = new();

    [HutongGames.PlayMaker.Tooltip("Repeat every frame. Useful if the variables are changing and you're waiting for a particular result.")]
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
        if (modeEvents.TryGetValue(AngelModeManager.CurrentMode, out FsmEvent modeEvent))
        {
            Fsm.Event(modeEvent);
        }
        else
        {
            throw new InvalidKeyException($"Mode {AngelModeManager.CurrentMode} is not mapped to any FsmEvent.");
        }   
    }
}
