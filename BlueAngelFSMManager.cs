using System.Collections;
using System.Linq;
using System.Text.RegularExpressions;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using Silksong.FsmUtil;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Elementia;

internal static class BlueAngelFSMManager
{
    private static FsmEvent FinishedEvent => FsmEvent.Finished;
    private static string FinishedEventName => FinishedEvent.Name;
    
    private static GameObject _blueAngelGameObject;
    private static FsmOwnerDefault OwnerDefault => new FsmOwnerDefault {
        ownerOption = OwnerDefaultOption.UseOwner,
    };
    private static PlayMakerFSM ControlFSM => _blueAngelGameObject.LocateMyFSM("Control");

    private static Rect LensGrabStateRect => ControlFSM.GetState("Lens Grab").Position;
    private static string CastStateName => ControlFSM.GetState("Cast").Name;
    private static string RecoverStateName => ControlFSM.GetState("Recover").Name;

    private static FsmState _checkAngelModeState;
    private static Rect CheckAngelModeStateRect => _checkAngelModeState.Position;
    
    internal static IEnumerator ModifyFSMs(GameObject blueAngelGameObject)
    {
        _blueAngelGameObject = blueAngelGameObject;

        if (!AssetManager.IsLoaded)
        {
            yield return AssetManager.Load();
            yield return new WaitUntil(() => AssetManager.IsLoaded);   
        }
        
        RemoveStuns(blueAngelGameObject);
        ModifyBlueAngelControlFSM();

        UpdateRapidShotFSMs();
    }

    private static void RemoveStuns(GameObject blueAngelGameObject)
    {
        Object.Destroy(blueAngelGameObject.LocateMyFSM("Stun Control"));
    }

    private static void ModifyBlueAngelControlFSM()
    {
        // ControlFSM.AddMethod("Enter", () => AngelModeManager.ChangeMode(AngelMode.Magma));
        
        AddElementalCommon();
        AddIceAttacks();
        AddMagmaAttacks();
        AddMuckAttacks();
        AddPlasmiumAttacks();
        AddVoidAttacks();

        AddModeSwitchSequence();
    }

    private static void UpdateRapidShotFSMs()
    {
        foreach (var fsm in GameObject.Find("RapidShot Control").GetComponentsInChildren<PlayMakerFSM>()
                     .Where(fsm => Regex.IsMatch(fsm.name, "RapidShot [A-Z]") && fsm.FsmName == "Control"))
        {
            UpdateRapidShotControlFSM(fsm);
        }
    }

    private static void UpdateRapidShotControlFSM(PlayMakerFSM rapidShotControlFSM)
    {
        // rapidShotControlFsm.RemoveAction("Firing", 8);
    }

    private static void AddElementalCommon()
    {
        var elementalEvent = new FsmEvent("ELEMENTAL");
        
        FsmState setTelePosState = ControlFSM.GetState("Set Tele Pos");

        FsmState setElementalState = ControlFSM.CopyState("Set RapidShot", "Set Elemental");
        FsmState setTKState = ControlFSM.GetState("Set TK");
        setElementalState.Position = new Rect(setTKState.Position.position + Vector2.left * 200, setTKState.Position.size);
        setElementalState.GetAction<SetStringValue>(0).stringValue = elementalEvent.Name;

        setElementalState.ChangeTransition(FinishedEventName, setTelePosState.Name);
        
        for (int phase = 1; phase <= 3; phase++)
        {
            var choiceState = ControlFSM.GetState($"Choice P{phase}");
            
            foreach (var sendRandomEvent in choiceState?.GetActionsOfType<SendRandomEventV4>())
            {
                sendRandomEvent.events = sendRandomEvent.events.Append(elementalEvent).ToArray();
                sendRandomEvent.weights = sendRandomEvent.weights.Append(1).ToArray();
                sendRandomEvent.eventMax = sendRandomEvent.eventMax.Append(1).ToArray();
                sendRandomEvent.missedMax = sendRandomEvent.missedMax.Append(1).ToArray();
            }
        
            choiceState.AddTransition(elementalEvent.Name, setElementalState.Name);
        }
        
        _checkAngelModeState = ControlFSM.AddState("Check Angel Mode");
        _checkAngelModeState.Position = new Rect(LensGrabStateRect.position + Vector2.right * 200, LensGrabStateRect.size);
        _checkAngelModeState.AddActions(
            new CheckAngelModeAction {
                everyFrame = false,
            }
        );
        
        FsmState castTypeState = ControlFSM.GetState("Cast Type");
        castTypeState.AddTransition(elementalEvent.Name, _checkAngelModeState.Name);
    }
    
    
    
    private static void AddElementalAttack(AngelMode mode, FsmState firstState, FsmState lastState)
    {
        var elementalEventName = mode.ToString().ToUpperInvariant();
        var elementalEvent = new FsmEvent(elementalEventName);
        _checkAngelModeState.AddTransition(elementalEventName, firstState.Name);
        _checkAngelModeState.GetAction<CheckAngelModeAction>(0).modeEvents[mode] = elementalEvent;
        if (lastState.HasTransition(ControlFSM.GetTransition(lastState.Name, FinishedEventName)))
        {
            lastState.ChangeTransition(FinishedEventName, RecoverStateName);    
        }
        else
        {
            
            lastState.AddTransition(FinishedEventName, RecoverStateName);   
        }
    }

    private static void AddIceAttacks()
    {
        FsmGameObject lastSummonedCrystalObjVar = ControlFSM.AddGameObjectVariable("Last Summoned Crystal");
        var lastSummonedCrystalOwner = new FsmOwnerDefault {
            ownerOption = OwnerDefaultOption.SpecifyGameObject,
            gameObject = lastSummonedCrystalObjVar,
        };
        FsmGameObject driftersParentObjVar = ControlFSM.AddGameObjectVariable("Drifters Parent");
        driftersParentObjVar.Value = BlueAngelArenaModifier.DriftersParent;
        
        FsmInt summonCrystalsCountIntVar = ControlFSM.AddIntVariable("Summon Crystals Count");
        FsmInt numDriftersIntVar  = ControlFSM.AddIntVariable("Num Drifters");
        
        var resummonEvent = new FsmEvent("RESUMMON");
        
        FsmState summonResetState = ControlFSM.CopyState(CastStateName, "Summon Reset");
        summonResetState.Position = new Rect(CheckAngelModeStateRect.position + new Vector2(-300, 400), CheckAngelModeStateRect.size);
        summonResetState.RemoveAction(2);
        summonResetState.AddActions(
            new SetIntValue {
                intVariable = summonCrystalsCountIntVar,
                intValue = 0,
                everyFrame = false,
            },
            new GetChildCount {
                gameObject = new FsmOwnerDefault {
                    ownerOption = OwnerDefaultOption.SpecifyGameObject,
                    gameObject = driftersParentObjVar,
                },
                storeResult = numDriftersIntVar,
            }
        );
        
        FsmState summonCrystalState = ControlFSM.AddState("Summon Crystals");
        summonCrystalState.Position = new Rect(summonResetState.Position.position + Vector2.up * 100, summonResetState.Position.size);
        summonCrystalState.AddActions(
            new GetChildNum {
                gameObject = new FsmOwnerDefault {
                    ownerOption = OwnerDefaultOption.SpecifyGameObject,
                    gameObject = driftersParentObjVar
                },
                childIndex = summonCrystalsCountIntVar,
                store = lastSummonedCrystalObjVar,
            },
            new SendEventToGameObjectOptimized {
                target = lastSummonedCrystalOwner,
                sendEvent = CrystalDrifter.SummonEventName,
                everyFrame = false,
            },
            new IntAdd {
                intVariable = summonCrystalsCountIntVar,
                add = 1,
                everyFrame = false,
            }
        );
        summonResetState.ChangeTransition(FinishedEventName, summonCrystalState.Name);
        
        FsmState checkSummonCountState = ControlFSM.AddState("Check Summon Count");
        checkSummonCountState.Position = new Rect(summonCrystalState.Position.position + Vector2.up * 100, summonCrystalState.Position.size);
        checkSummonCountState.AddActions(
            new IntCompare {
                integer1 = summonCrystalsCountIntVar,
                integer2 = numDriftersIntVar,
                greaterThan = FinishedEvent,
                equal = FinishedEvent,
                lessThan = resummonEvent,
                everyFrame = false,
            }
        );

        summonCrystalState.AddTransition(FinishedEventName, checkSummonCountState.Name);
        checkSummonCountState.AddTransition(resummonEvent.Name, summonCrystalState.Name);
        
        FsmState summonCrystalEndState = ControlFSM.AddState("Summon Crystals End");
        summonCrystalEndState.Position = new Rect(checkSummonCountState.Position.position + Vector2.up * 100, checkSummonCountState.Position.size);
        summonCrystalEndState.AddActions(
            new Wait {
                time = 0.5f,
            }
        );
        
        checkSummonCountState.AddTransition(FinishedEventName, summonCrystalEndState.Name);
        
        AddElementalAttack(AngelMode.Ice, summonResetState, summonCrystalEndState);
    }

    private static void AddMagmaAttacks()
    {
        FsmState throwBombsState = ControlFSM.CopyState(CastStateName, "Throw Bombs");
        throwBombsState.Position = new Rect(CheckAngelModeStateRect.position + new Vector2(-150, 400), CheckAngelModeStateRect.size);
        throwBombsState.GetAction<Wait>(2).time = 0.5f;
        throwBombsState.AddActions(
            new FlingObjectsFromGlobalPoolVelTime {
                gameObject = AssetManager.Get("DF Bomb Rock") as  GameObject,
                spawnPoint = _blueAngelGameObject,
                position = Vector3.up * 2,
                frequency = 0.25f,
                spawnMin = 1,
                spawnMax = 1,
                speedMinX = -20,
                speedMaxX = -10,
                speedMinY = 10,
                speedMaxY = 20,
                originVariationX = -0.25f,
                originVariationY = 0,
                startDelay = 0,
            },
            new FlingObjectsFromGlobalPoolVelTime {
                gameObject = AssetManager.Get("DF Bomb Rock") as  GameObject,
                spawnPoint = _blueAngelGameObject,
                position = Vector3.up * 2,
                frequency = 0.25f,
                spawnMin = 1,
                spawnMax = 1,
                speedMinX = 10,
                speedMaxX = 20,
                speedMinY = 10,
                speedMaxY = 20,
                originVariationX = 0.25f,
                originVariationY = 0,
                startDelay = 0,
            }
        );

        AddElementalAttack(AngelMode.Magma, throwBombsState, throwBombsState);
    }
    
    private static void AddMuckAttacks()
    {
        FsmState throwMaggotBlobsState = ControlFSM.CopyState(CastStateName, "Throw Maggot Blobs");
        throwMaggotBlobsState.Position = new Rect(CheckAngelModeStateRect.position + new Vector2(0, 400), CheckAngelModeStateRect.size);
        throwMaggotBlobsState.GetAction<Wait>(2).time = 0.5f;
        throwMaggotBlobsState.AddActions(
            new FlingObjectsFromGlobalPoolVelTime {
                gameObject = AssetManager.Get("Chef Maggot Blob") as  GameObject,
                spawnPoint = _blueAngelGameObject,
                position = Vector3.up * 2,
                frequency = 0.065f,
                spawnMin = 1,
                spawnMax = 1,
                speedMinX = -30,
                speedMaxX = -10,
                speedMinY = 10,
                speedMaxY = 20,
                originVariationX = -0.25f,
                originVariationY = 0,
                startDelay = 0,
            },
            new FlingObjectsFromGlobalPoolVelTime {
                gameObject = AssetManager.Get("Chef Maggot Blob") as  GameObject,
                spawnPoint = _blueAngelGameObject,
                position = Vector3.up * 2,
                frequency = 0.065f,
                spawnMin = 1,
                spawnMax = 1,
                speedMinX = 10,
                speedMaxX = 30,
                speedMinY = 10,
                speedMaxY = 20,
                originVariationX = 0.25f,
                originVariationY = 0,
                startDelay = 0,
            }
        );

        AddElementalAttack(AngelMode.Muck, throwMaggotBlobsState, throwMaggotBlobsState);
    }
    
    private static void AddPlasmiumAttacks()
    {
        FsmState throwLifebloodState = ControlFSM.CopyState(CastStateName, "Throw Lifeblood");
        throwLifebloodState.Position = new Rect(CheckAngelModeStateRect.position + new Vector2(150, 400), CheckAngelModeStateRect.size);
        throwLifebloodState.GetAction<Wait>(2).time = 0.5f;
        throwLifebloodState.AddActions(
            new FlingObjectsFromGlobalPoolVelTime {
                gameObject = AssetManager.Get("Lifeblood Projectile") as GameObject,
                spawnPoint = _blueAngelGameObject,
                position = Vector3.up * 2,
                frequency = 0.1f,
                spawnMin = 1,
                spawnMax = 1,
                speedMinX = -30,
                speedMaxX = -10,
                speedMinY = 5,
                speedMaxY = 15,
                originVariationX = -0.25f,
                originVariationY = 0,
                startDelay = 0,
            },
            new FlingObjectsFromGlobalPoolVelTime {
                gameObject = AssetManager.Get("Lifeblood Projectile") as GameObject,
                spawnPoint = _blueAngelGameObject,
                position = Vector3.up * 2,
                frequency = 0.1f,
                spawnMin = 1,
                spawnMax = 1,
                speedMinX = 10,
                speedMaxX = 30,
                speedMinY = 5,
                speedMaxY = 15,
                originVariationX = 0.25f,
                originVariationY = 0,
                startDelay = 0,
            }
        );

        AddElementalAttack(AngelMode.Plasmium, throwLifebloodState, throwLifebloodState);
    }
    
    private static void AddVoidAttacks()
    {
        FsmState throwGlobsState = ControlFSM.CopyState(CastStateName, "Throw Abyss Globs");
        throwGlobsState.Position = new Rect(CheckAngelModeStateRect.position + new Vector2(350, 400), CheckAngelModeStateRect.size);
        throwGlobsState.AddActions(
            new Wait {
                time = 0.5f,
                finishEvent = FsmEvent.Finished,
            },
            new FlingObjectsFromGlobalPoolVelTime {
                gameObject = AssetManager.Get("Abyss Vomit Glob") as GameObject,
                spawnPoint = _blueAngelGameObject,
                position = Vector3.up * 2,
                frequency = 0.08f,
                spawnMin = 1,
                spawnMax = 1,
                speedMinX = -30,
                speedMaxX = -10,
                speedMinY = 10,
                speedMaxY = 20,
                originVariationX = 0,
                originVariationY = 0,
                startDelay = 0,
            },
            new FlingObjectsFromGlobalPoolVelTime {
                gameObject = AssetManager.Get("Abyss Vomit Glob") as GameObject,
                spawnPoint = _blueAngelGameObject,
                position = Vector3.up * 2,
                frequency = 0.08f,
                spawnMin = 1,
                spawnMax = 1,
                speedMinX = 10,
                speedMaxX = 30,
                speedMinY = 10,
                speedMaxY = 20,
                originVariationX = 0,
                originVariationY = 0,
                startDelay = 0,
            }
        );

        AddElementalAttack(AngelMode.Void, throwGlobsState, throwGlobsState);
    }

    private static void AddModeSwitchSequence()
    {
        FsmInt attackCountIntVar = ControlFSM.AddIntVariable("Attack Count");
        FsmInt minAttacksBeforeCanModeChangeIntvar = ControlFSM.AddIntVariable("Min Attacks Before Can Mode Change");
        minAttacksBeforeCanModeChangeIntvar.Value = 3;

        var endEvent = FsmEvent.FindEvent("END");

        FsmState checkCanChangeModeState = ControlFSM.AddState("Check Can Change Mode");
        FsmState castTypeState = ControlFSM.GetState("Cast Type");
        checkCanChangeModeState.Position = new Rect(castTypeState.Position.position + new Vector2(-200, -200), castTypeState.Position.size);
        checkCanChangeModeState.AddActions(
            new IntCompare {
                integer1 = attackCountIntVar,
                integer2 = minAttacksBeforeCanModeChangeIntvar,
                greaterThan = FinishedEvent,
                equal = FinishedEvent,
                lessThan = endEvent,
                everyFrame = false,
            }
        );
        checkCanChangeModeState.AddTransition(endEvent.Name, "Phase Check");

        var changeModeEvent = new FsmEvent("CHANGE MODE");

        for (int phase = 1; phase <= 3; phase++)
        {
            FsmState choiceState = ControlFSM.GetState($"Choice P{phase}");
            choiceState.AddTransition(changeModeEvent.Name, checkCanChangeModeState.Name);
            foreach (var sendRandomEvent in choiceState.GetActionsOfType<SendRandomEventV4>())
            {
                sendRandomEvent.events = sendRandomEvent.events.Append(changeModeEvent).ToArray();
                sendRandomEvent.weights = sendRandomEvent.weights.Append(2).ToArray();
                sendRandomEvent.eventMax = sendRandomEvent.eventMax.Append(1).ToArray();
                sendRandomEvent.missedMax = sendRandomEvent.missedMax.Append(1).ToArray();
            }
        }
        
        FsmState setModeChangeState = ControlFSM.CopyState("Set RapidShot", "Set Mode Change");
        FsmState setTeleAttackState = ControlFSM.GetState("Set Tele Attack");
        setModeChangeState.Position = new Rect(setTeleAttackState.Position.position + Vector2.right * 150, setTeleAttackState.Position.size);
        setModeChangeState.GetAction<SetStringValue>(0).stringValue = changeModeEvent.Name;
        
        FsmState changeModeAnticState =  ControlFSM.AddState("Change Mode Antic");
        changeModeAnticState.Position = new Rect(checkCanChangeModeState.Position.position + Vector2.up * 100, checkCanChangeModeState.Position.size);
        changeModeAnticState.AddActions(
            new SetIntValue {
              intVariable  = attackCountIntVar,
              intValue = 0,
              everyFrame = false,
            },
            new Tk2dPlayAnimationWithEvents {
                gameObject = OwnerDefault,
                clipName = "Antic",
                animationTriggerEvent = new FsmEvent(string.Empty),
                animationCompleteEvent = FinishedEvent,
            }
        );
        castTypeState.AddTransition(changeModeEvent.Name, changeModeAnticState.Name);
        checkCanChangeModeState.AddTransition(FinishedEventName, changeModeAnticState.Name);
        
        FsmState changeModeState =  ControlFSM.CopyState("Cast", "Change Mode");
        changeModeState.Position = new Rect(changeModeAnticState.Position.position + Vector2.up * 100, changeModeAnticState.Position.size);
        changeModeState.AddMethod(AngelModeManager.ChangeRandomMode);
        
        changeModeAnticState.AddTransition(FinishedEventName, changeModeState.Name);
        var incrementAttackCountAction = new IntAdd {
            intVariable = attackCountIntVar,
            add = 1,
        };
        changeModeState.ChangeTransition(FinishedEventName, RecoverStateName);
        
        ControlFSM.AddAction("Bubble Form 2", incrementAttackCountAction);
        ControlFSM.AddAction("Cast", incrementAttackCountAction);
        ControlFSM.InsertAction("Check Angel Mode", incrementAttackCountAction, 0);
        ControlFSM.AddAction("Dive End", incrementAttackCountAction);
        ControlFSM.AddAction("Tele Attack End", incrementAttackCountAction);
    }
}