using System.Collections;
using System.Linq;
using System.Text.RegularExpressions;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using Silksong.FsmUtil;
using UnityEngine;

namespace Elementia;

internal class BlueAngelFSMManager : MonoBehaviour
{
    private FsmEvent FinishedEvent => FsmEvent.Finished;
    private string FinishedEventName => FinishedEvent.Name;
    
    private FsmOwnerDefault OwnerDefault => new FsmOwnerDefault {
        ownerOption = OwnerDefaultOption.UseOwner,
        gameObject = gameObject,
    };
    private PlayMakerFSM _controlFSM => gameObject.LocateMyFSM("Control");

    private FsmState _checkAngelModeState;
    private Rect CheckAngelModeStateRect => _checkAngelModeState.Position;

    private Vector3 _mouthOffset = new Vector3(0, 3, -0.1f);

    private IEnumerator Start()
    {
        if (!AssetManager.IsLoaded)
        {
            yield return AssetManager.Load();
            yield return new WaitUntil(() => AssetManager.IsLoaded);
        }
        
        RemoveStuns();
        ModifyBlueAngelControlFSM();

        UpdateRapidShotFSMs();
    }

    private void RemoveStuns()
    {
        Destroy(gameObject.LocateMyFSM("Stun Control"));
    }

    private void ModifyBlueAngelControlFSM()
    {
        AddElementalCommon();
        AddElectricAttacks();
        AddIceAttacks();
        AddMagmaAttacks();
        AddMuckAttacks();
        AddPlasmiumAttacks();
        AddVoidAttacks();

        AddModeSwitchSequence();
    }

    private void UpdateRapidShotFSMs()
    {
        foreach (var fsm in GameObject.Find("RapidShot Control").GetComponentsInChildren<PlayMakerFSM>()
                     .Where(fsm => Regex.IsMatch(fsm.name, "RapidShot [A-Z]") && fsm.FsmName == "Control"))
        {
            UpdateRapidShotControlFSM(fsm);
        }
    }

    private void UpdateRapidShotControlFSM(PlayMakerFSM rapidShotControlFSM)
    {
        // rapidShotControlFsm.RemoveAction("Firing", 8);
    }

    private void AddElementalCommon()
    {
        var elementalEvent = new FsmEvent("ELEMENTAL");
        
        FsmState setTelePosState = _controlFSM.GetState("Set Tele Pos")!;

        FsmState setElementalState = _controlFSM.CopyState("Set RapidShot", "Set Elemental");
        FsmState setTKState = _controlFSM.GetState("Set TK")!;
        setElementalState.Position = new Rect(setTKState.Position.position + Vector2.left * 200, setTKState.Position.size);
        setElementalState.GetAction<SetStringValue>(0)?.stringValue = elementalEvent.Name;

        setElementalState.ChangeTransition(FinishedEventName, setTelePosState.Name);
        
        for (int phase = 1; phase <= 3; phase++)
        {
            var choiceState = _controlFSM.GetState($"Choice P{phase}");
            
            foreach (var sendRandomEvent in choiceState?.GetActionsOfType<SendRandomEventV4>())
            {
                sendRandomEvent.events = sendRandomEvent.events.Append(elementalEvent).ToArray();
                sendRandomEvent.weights = sendRandomEvent.weights.Append(1).ToArray();
                sendRandomEvent.eventMax = sendRandomEvent.eventMax.Append(1).ToArray();
                sendRandomEvent.missedMax = sendRandomEvent.missedMax.Append(1).ToArray();
            }
        
            choiceState.AddTransition(elementalEvent.Name, setElementalState.Name);
        }
        
        _checkAngelModeState = _controlFSM.AddState("Check Angel Mode");
        var lensGrabStatePos =  _controlFSM.GetState("Lens Grab")!.Position;
        _checkAngelModeState.Position = new Rect(lensGrabStatePos.position + Vector2.right * 200, lensGrabStatePos.size);
        _checkAngelModeState.AddActions(
            new CheckAngelModeAction {
                everyFrame = false,
            }
        );
        
        FsmState castTypeState = _controlFSM.GetState("Cast Type");
        castTypeState.AddTransition(elementalEvent.Name, _checkAngelModeState.Name);
    }
    
    private void AddElementalAttack(AngelMode mode, FsmState firstState, FsmState lastState)
    {
        var elementalEventName = mode.ToString().ToUpperInvariant();
        var elementalEvent = new FsmEvent(elementalEventName);
        _checkAngelModeState.AddTransition(elementalEventName, firstState.Name);
        _checkAngelModeState.GetAction<CheckAngelModeAction>(0).modeEvents[mode] = elementalEvent;
        if (lastState.HasTransition(_controlFSM.GetTransition(lastState.Name, FinishedEventName)))
        {
            lastState.ChangeTransition(FinishedEventName, "Recover");    
        }
        else
        {
            lastState.AddTransition(FinishedEventName, "Recover");   
        }
    }
    
    private void AddElectricAttacks()
    {
        FsmGameObject currentZapObjVar = _controlFSM.AddGameObjectVariable("Current Zap");
        
        FsmInt zapIndexIntVar = _controlFSM.AddIntVariable("Zap Index");
        FsmInt numZapsIntVar = _controlFSM.AddIntVariable("Num Zaps Int");

        var restartEvent = new FsmEvent("RESTART");
        
        FsmState getNumZapsState = _controlFSM.AddState("Get Num Zaps");
        getNumZapsState.Position = new Rect(CheckAngelModeStateRect.position + new Vector2(-300, 300), CheckAngelModeStateRect.size);
        var arenaModifier = FindFirstObjectByType<BlueAngelArenaModifier>();
        getNumZapsState.AddActions(
            new GetChildCount {
                gameObject = new FsmOwnerDefault {
                    ownerOption = OwnerDefaultOption.SpecifyGameObject,
                    gameObject = arenaModifier.JellyZapParent,
                },
                storeResult = numZapsIntVar,
            }
        );
        
        FsmState resetZapsState = _controlFSM.CopyState("Cast", "Reset Zaps");
        resetZapsState.Position = new Rect(getNumZapsState.Position.position + Vector2.up * 100, getNumZapsState.Position.size);
        resetZapsState.GetAction<Wait>(2)?.time = 0.5f;
        resetZapsState.AddActions(
            new SetIntValue {
                intVariable = zapIndexIntVar,
                intValue = 0,
                everyFrame = false,
            }
        );
        getNumZapsState.AddTransition(FinishedEventName, resetZapsState.Name);

        FsmState startZapState = _controlFSM.AddState("Start Zap");
        startZapState.Position = new Rect(resetZapsState.Position.position + Vector2.up * 100, resetZapsState.Position.size);
        startZapState.AddActions(
            new GetChildNum {
                gameObject = new FsmOwnerDefault { 
                    ownerOption = OwnerDefaultOption.SpecifyGameObject,
                    gameObject = arenaModifier.JellyZapParent,
                },
                childIndex = zapIndexIntVar,
                store = currentZapObjVar,
            },
            new ActivateGameObject {
                gameObject = new FsmOwnerDefault {
                    ownerOption = OwnerDefaultOption.SpecifyGameObject,
                    gameObject = currentZapObjVar,
                },
                activate = true,
                recursive = false,
                resetOnExit = false,
                everyFrame = false,
            },
            new IntAdd {
                intVariable = zapIndexIntVar,
                add = 1,
                everyFrame = false,
            }
        );
        resetZapsState.ChangeTransition(FinishedEventName, startZapState.Name);
        
        FsmState checkZapAgainState = _controlFSM.AddState("Check Zap Again");
        checkZapAgainState.Position = new Rect(startZapState.Position.position + Vector2.up * 100, startZapState.Position.size);
        checkZapAgainState.AddActions(
            new IntCompare {
                integer1 = zapIndexIntVar,
                integer2 = numZapsIntVar,
                greaterThan = FinishedEvent,
                equal = FinishedEvent,
                lessThan = restartEvent,
                everyFrame = false,
            }
        );
        checkZapAgainState.AddTransition(restartEvent.Name, startZapState.Name);
        startZapState.AddTransition(FinishedEventName, checkZapAgainState.Name);

        AddElementalAttack(AngelMode.Electric, getNumZapsState, checkZapAgainState);
    }

    private void AddIceAttacks()
    {
        FsmGameObject lastSummonedCrystalObjVar = _controlFSM.AddGameObjectVariable("Last Summoned Crystal");
        var lastSummonedCrystalOwner = new FsmOwnerDefault {
            ownerOption = OwnerDefaultOption.SpecifyGameObject,
            gameObject = lastSummonedCrystalObjVar,
        };
        FsmGameObject driftersParentObjVar = _controlFSM.AddGameObjectVariable("Drifters Parent");
        var arenaModifier = FindFirstObjectByType<BlueAngelArenaModifier>();
        driftersParentObjVar.Value = arenaModifier.DriftersParent;
        
        FsmInt summonCrystalsCountIntVar = _controlFSM.AddIntVariable("Summon Crystals Count");
        FsmInt numDriftersIntVar  = _controlFSM.AddIntVariable("Num Drifters");
        
        var resummonEvent = new FsmEvent("RESUMMON");
        
        FsmState summonResetState = _controlFSM.CopyState("Cast", "Summon Reset");
        summonResetState.Position = new Rect(CheckAngelModeStateRect.position + new Vector2(-100, 300), CheckAngelModeStateRect.size);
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
        
        FsmState summonCrystalState = _controlFSM.AddState("Summon Crystals");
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
        
        FsmState checkSummonCountState = _controlFSM.AddState("Check Summon Count");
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
        
        FsmState summonCrystalEndState = _controlFSM.AddState("Summon Crystals End");
        summonCrystalEndState.Position = new Rect(checkSummonCountState.Position.position + Vector2.up * 100, checkSummonCountState.Position.size);
        summonCrystalEndState.AddActions(
            new Wait {
                time = 0.5f,
                finishEvent = FinishedEvent,
            }
        );
        
        checkSummonCountState.AddTransition(FinishedEventName, summonCrystalEndState.Name);
        
        AddElementalAttack(AngelMode.Ice, summonResetState, summonCrystalEndState);
    }

    private void AddMagmaAttacks()
    {
        FsmState throwBombsState = _controlFSM.CopyState("Cast", "Throw Bombs");
        throwBombsState.Position = new Rect(CheckAngelModeStateRect.position + new Vector2(100, 300), CheckAngelModeStateRect.size);
        throwBombsState.GetAction<Wait>(2)?.time = 0.5f;
        throwBombsState.AddActions(
            new FlingObjectsFromGlobalPoolVelTime {
                gameObject = AssetManager.Get("DF Bomb Rock") as  GameObject,
                spawnPoint = gameObject,
                position = _mouthOffset,
                frequency = 0.2f,
                spawnMin = 1,
                spawnMax = 1,
                speedMinX = -20,
                speedMaxX = -10,
                speedMinY = 10,
                speedMaxY = 20,
                originVariationX = 0,
                originVariationY = 0,
                startDelay = 0,
            },
            new FlingObjectsFromGlobalPoolVelTime {
                gameObject = AssetManager.Get("DF Bomb Rock") as  GameObject,
                spawnPoint = gameObject,
                position = _mouthOffset,
                frequency = 0.2f,
                spawnMin = 1,
                spawnMax = 1,
                speedMinX = 10,
                speedMaxX = 20,
                speedMinY = 10,
                speedMaxY = 20,
                originVariationX = 0,
                originVariationY = 0,
                startDelay = 0,
            }
        );

        AddElementalAttack(AngelMode.Magma, throwBombsState, throwBombsState);
    }
    
    private void AddMuckAttacks()
    {
        FsmFloat thrownMaggotBlobVelXFloatVar = _controlFSM.AddFloatVariable("Thrown Maggot Blob Velocity X");
        
        FsmGameObject thrownMaggotBlobObjVar = _controlFSM.AddGameObjectVariable("Thrown Maggot Blob");
        var thrownMaggotBlobOwner = new FsmOwnerDefault {
            ownerOption = OwnerDefaultOption.SpecifyGameObject,
            gameObject = thrownMaggotBlobObjVar,
        };
            
        FsmInt thrownBlobCountIntVar = _controlFSM.AddIntVariable("Thrown Blob Count");
        FsmInt maxThrownBlobsIntVar =  _controlFSM.AddIntVariable("Max Thrown Blobs");
        maxThrownBlobsIntVar.Value = 6;

        var rethrowEvent = new FsmEvent("RETHROW");
        
        FsmState startThrowMaggotBlobsState = _controlFSM.CopyState("Cast", "Start Throw Maggot Blobs");
        startThrowMaggotBlobsState.Position = new Rect(CheckAngelModeStateRect.position + new Vector2(300, 300), CheckAngelModeStateRect.size + Vector2.right * 50);
        // Remove Wait action
        startThrowMaggotBlobsState.RemoveAction(2);
        startThrowMaggotBlobsState.AddActions(
            new SetIntValue {
                intVariable = thrownBlobCountIntVar,
                intValue = 0,
                everyFrame = false,
            }
        );
        
        FsmState throwMaggotBlobsState = _controlFSM.AddState("Throw Maggot Blobs");
        throwMaggotBlobsState.Position = new Rect(startThrowMaggotBlobsState.Position.position + Vector2.up * 100, startThrowMaggotBlobsState.Position.size);
        throwMaggotBlobsState.AddActions(
            new SpawnObjectFromGlobalPool {
                gameObject = AssetManager.Get("Chef Maggot Blob") as GameObject,
                spawnPoint = gameObject,
                position = _mouthOffset,
                rotation = Vector3.zero,
                storeObject = thrownMaggotBlobObjVar,
            },
            new RandomFloatV2 {
                min = -30,
                max = -10,
                storeResult = thrownMaggotBlobVelXFloatVar,
                everyFrame = false,
            },
            new SetFsmFloat {
                gameObject = new FsmOwnerDefault {
                    ownerOption = OwnerDefaultOption.SpecifyGameObject,
                    gameObject = thrownMaggotBlobObjVar,
                },
                fsmName = "Control",
                variableName = "Velocity X",
                setValue = thrownMaggotBlobVelXFloatVar,
                everyFrame = false,
            },
            new SetFsmFloat {
                gameObject = thrownMaggotBlobOwner,
                fsmName = "Control",
                variableName = "Launch Y Min",
                setValue = 10,
                everyFrame = false,
            },
            new SetFsmFloat {
                gameObject = thrownMaggotBlobOwner,
                fsmName = "Control",
                variableName = "Launch Y Max",
                setValue = 20,
                everyFrame = false,
            },
            new Translate {
                gameObject  = thrownMaggotBlobOwner,
                vector = Vector3.zero,
                x = 0,
                y = 1,
                z = 0,
                space = Space.Self,
                everyFrame = false,
                lateUpdate = false,
            },
            new SpawnObjectFromGlobalPool {
                gameObject = AssetManager.Get("Chef Maggot Blob") as GameObject,
                spawnPoint = gameObject,
                position = _mouthOffset,
                rotation = Vector3.zero,
                storeObject = thrownMaggotBlobObjVar,
            },
            new RandomFloatV2 {
                min = 10,
                max = 30,
                storeResult = thrownMaggotBlobVelXFloatVar,
                everyFrame = false,
            },
            new SetFsmFloat {
                gameObject = thrownMaggotBlobOwner,
                fsmName = "Control",
                variableName = "Velocity X",
                setValue = thrownMaggotBlobVelXFloatVar,
            },
            new SetFsmFloat {
                gameObject = thrownMaggotBlobOwner,
                fsmName = "Control",
                variableName = "Launch Y Min",
                setValue = 10,
                everyFrame = false,
            },
            new SetFsmFloat {
                gameObject = thrownMaggotBlobOwner,
                fsmName = "Control",
                variableName = "Launch Y Max",
                setValue = 20,
                everyFrame = false,
            },
            new Translate {
                gameObject  = thrownMaggotBlobOwner,
                vector = Vector3.zero,
                x = 0,
                y = 1,
                z = 0,
                space = Space.Self,
                everyFrame = false,
                lateUpdate = false,
            },
            new IntAdd {
                intVariable = thrownBlobCountIntVar,
                add = 2,
                everyFrame = false,
            },
            new Wait {
                time = 0.125f,
                finishEvent = FinishedEvent,
            }
        );
        startThrowMaggotBlobsState.ChangeTransition(FinishedEventName, throwMaggotBlobsState.Name);
        
        FsmState checkRethrowBlobsState =  _controlFSM.AddState("Check Rethrow Blobs");
        checkRethrowBlobsState.Position = new Rect(throwMaggotBlobsState.Position.position + Vector2.up * 100, throwMaggotBlobsState.Position.size);
        checkRethrowBlobsState.AddActions(
            new IntCompare {
                integer1 = thrownBlobCountIntVar,
                integer2 = maxThrownBlobsIntVar,
                greaterThan = FinishedEvent,
                equal = FinishedEvent,
                lessThan = rethrowEvent,
                everyFrame = false,
            }
        );
        throwMaggotBlobsState.AddTransition(FinishedEventName, checkRethrowBlobsState.Name);
        checkRethrowBlobsState.AddTransition(rethrowEvent.Name, throwMaggotBlobsState.Name);

        AddElementalAttack(AngelMode.Muck, startThrowMaggotBlobsState, checkRethrowBlobsState);
    }
    
    private void AddPlasmiumAttacks()
    {
        FsmState throwLifebloodState = _controlFSM.CopyState("Cast", "Throw Lifeblood");
        throwLifebloodState.Position = new Rect(CheckAngelModeStateRect.position + new Vector2(500, 300), CheckAngelModeStateRect.size);
        throwLifebloodState.GetAction<Wait>(2)?.time = 0.5f;
        throwLifebloodState.AddActions(
            new FlingObjectsFromGlobalPoolVelTime {
                gameObject = AssetManager.Get("Lifeblood Projectile") as GameObject,
                spawnPoint = gameObject,
                position = _mouthOffset,
                frequency = 0.08f,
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
                spawnPoint = gameObject,
                position = _mouthOffset,
                frequency = 0.08f,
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
    
    private void AddVoidAttacks()
    {
        FsmState throwGlobsState = _controlFSM.CopyState("Cast", "Throw Abyss Globs");
        throwGlobsState.Position = new Rect(CheckAngelModeStateRect.position + new Vector2(700, 300), CheckAngelModeStateRect.size);
        throwGlobsState.AddActions(
            new Wait {
                time = 0.5f,
                finishEvent = FinishedEvent,
            },
            new FlingObjectsFromGlobalPoolVelTime {
                gameObject = AssetManager.Get("Abyss Vomit Glob") as GameObject,
                spawnPoint = gameObject,
                position = _mouthOffset,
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
                spawnPoint = gameObject,
                position = _mouthOffset,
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

    private void AddModeSwitchSequence()
    {
        FsmInt attackCountIntVar = _controlFSM.AddIntVariable("Attack Count");
        FsmInt minAttacksBeforeCanModeChangeIntvar = _controlFSM.AddIntVariable("Min Attacks Before Can Mode Change");
        minAttacksBeforeCanModeChangeIntvar.Value = 3;
        
        var incrementAttackCountAction = new IntAdd {
            intVariable = attackCountIntVar,
            add = 1,
        };
        
        _controlFSM.AddAction("Bubble Form 2", incrementAttackCountAction);
        _controlFSM.AddAction("Cast", incrementAttackCountAction);
        _controlFSM.InsertAction("Check Angel Mode", incrementAttackCountAction, 0);
        _controlFSM.AddAction("Dive End", incrementAttackCountAction);
        _controlFSM.AddAction("Tele Attack End", incrementAttackCountAction);
        
        FsmString attackEventStrVar = _controlFSM.GetStringVariable("Attack Event");
        
        var changeModeEvent = new FsmEvent("CHANGE MODE");
        var endEvent = FsmEvent.FindEvent("END");

        FsmState checkCanChangeModeState = _controlFSM.AddState("Check Can Change Mode");
        FsmState setTeleAttackState = _controlFSM.GetState("Set Tele Attack")!;
        checkCanChangeModeState.Position = new Rect(setTeleAttackState.Position.position + Vector2.right * 150, setTeleAttackState.Position.size);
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

        for (int phase = 1; phase <= 3; phase++)
        {
            FsmState choiceState = _controlFSM.GetState($"Choice P{phase}")!;
            foreach (var sendRandomEvent in choiceState.GetActionsOfType<SendRandomEventV4>())
            {
                sendRandomEvent.events = sendRandomEvent.events.Append(changeModeEvent).ToArray();
                sendRandomEvent.weights = sendRandomEvent.weights.Append(2).ToArray();
                sendRandomEvent.eventMax = sendRandomEvent.eventMax.Append(1).ToArray();
                sendRandomEvent.missedMax = sendRandomEvent.missedMax.Append(1).ToArray();
            }
            choiceState.AddTransition(changeModeEvent.Name, checkCanChangeModeState.Name);
        }
        
        FsmState changeModePauseState = _controlFSM.AddState("Change Mode Pause");
        changeModePauseState.Position = new Rect(checkCanChangeModeState.Position.position + Vector2.up * 100, checkCanChangeModeState.Position.size);
        changeModePauseState.AddActions(
            new Wait {
                time = 0.5f,
                finishEvent = FinishedEvent,
            }
        );
        checkCanChangeModeState.AddTransition(FinishedEventName, changeModePauseState.Name);
        
        var angelModeManager = FindFirstObjectByType<AngelModeManager>();
        FsmState changeModeState = _controlFSM.CopyState("Cast", "Change Mode");
        changeModeState.Position = new Rect(changeModePauseState.Position.position + Vector2.up * 100, changeModePauseState.Position.size);
        changeModeState.AddMethod(angelModeManager.ChangeRandomMode);
        changeModeState.InsertAction(
            new SetPosition2d {
                gameObject = OwnerDefault,
                vector = new Vector2(ArenaInfo.CenterX, ArenaInfo.CenterY),
                x = ArenaInfo.CenterX,
                y = ArenaInfo.CenterY,
                space = Space.World,
                everyFrame = false,
                lateUpdate = false,
            },
        0);
        changeModePauseState.AddTransition(FinishedEventName, changeModeState.Name);

        FsmState changeModeResetState = _controlFSM.AddState("Change Mode Reset");
        changeModeResetState.Position = new Rect(changeModeState.Position.position + Vector2.up * 100, changeModeState.Position.size);
        changeModeResetState.AddActions(
            new SetIntValue {
                intVariable  = attackCountIntVar,
                intValue = 0,
                everyFrame = false,
            },
            new SetStringValue {
                stringVariable = attackEventStrVar,
                stringValue = "IDLE",
                everyFrame = false,
            }
        );
        changeModeState.ChangeTransition(FinishedEventName, changeModeResetState.Name);
        changeModeResetState.AddTransition(FinishedEventName, "Set Tele Pos");
    }
}