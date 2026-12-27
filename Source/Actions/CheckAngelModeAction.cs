using System;
using System.Collections.Generic;
using HutongGames.PlayMaker;
using Silksong.FsmUtil;
using UnityEngine.AddressableAssets;
using Object = UnityEngine.Object;

namespace Elementia.Actions;

/// <summary>
/// Check the currently set <see cref="AngelMode" /> on the <see cref="AngelModeManager" />. 
/// </summary>
[ActionCategory("Blue Angel")]
public class CheckAngelModeAction : FsmStateAction
{
    private Dictionary<AngelMode, string> _modeEventsMap = new();

    [Tooltip("Repeat every frame. Useful if the variables are changing and you're waiting for a particular result.")]
    public bool everyFrame;

    /// <summary>
    /// Add a transition from an <see cref="AngelMode" /> to a new state.
    /// </summary>
    /// <param name="mode">The new <see cref="AngelMode" /> to add. </param>
    /// <param name="toStateName">The <see cref="FsmState" /> to connect this state to from the mode transition.</param>
    internal void AddModeTransition(AngelMode mode, string toStateName)
    {
        string modeEvent = mode.ToString().ToUpperInvariant();
        if (_modeEventsMap.TryAdd(mode, modeEvent))
        {
            State.AddTransition(modeEvent, toStateName);
        } 
        else
        {
            Elementia.Log.Warn($"Failed to add \"{modeEvent}\" to _modeAngelMap.");
        }
    }
    
    public override void Reset()
    {
        _modeEventsMap.Clear();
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
        
        if (_modeEventsMap.TryGetValue(angelModeManager.CurrentMode, out string modeEvent))
        {
            Fsm.Event(modeEvent);
        }
        else
        {
            Elementia.Log.Warn($"Mode {angelModeManager.CurrentMode.ToString()} is not mapped to any FsmEvent.");
            Finish();
        }   
    }
}
