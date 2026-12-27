using System.Collections;
using System.Linq;
using Elementia.Actions;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using Silksong.FsmUtil;
using UnityEngine;

namespace Elementia;

/// <summary>
/// Modifies Plasmidia's Control <see cref="PlayMakerFSM" />
/// </summary>
internal class BlueAngelFSMManager : MonoBehaviour
{
    private FsmEvent FinishedEvent => FsmEvent.Finished;
    private string FinishedEventName => FinishedEvent.Name;
    
    private FsmOwnerDefault OwnerDefault => new();
    private PlayMakerFSM _controlFSM => gameObject.LocateMyFSM("Control");

    private FsmState _checkAngelModeState;
    private Rect CheckAngelModeStateRect => _checkAngelModeState.Position;

    private BlueAngelArenaModifier _arenaModifier;

    private Vector3 _mouthOffset = new Vector3(0, 3, -0.1f);

    private IEnumerator Start()
    {
        _arenaModifier = FindFirstObjectByType<BlueAngelArenaModifier>();
        
        yield return new WaitUntil(() => AssetManager.IsLoaded && _arenaModifier.Ready);
        
        RemoveStuns();
        ModifyControlFSM();
    }

    private void RemoveStuns()
    {
        Destroy(gameObject.LocateMyFSM("Stun Control"));
    }

    private void ModifyControlFSM()
    {
        StartCoroutine(ChangeName());

        BlockLensGrabWhileRespawning();
        EnableSaltWaterOnBattleStart();
        AddLavaParticles();
        
        AddElementalCommon();
        AddElectricAttacks();
        AddIceAttacks();
        AddMagmaAttacks();
        AddMuckAttacks();
        AddPlasmiumAttacks();
        AddVoidAttacks();

        AddModeSwitchSequence();
    }

    private IEnumerator ChangeName()
    {
        var backerCreditsEnabledBoolVar = _controlFSM.AddBoolVariable("Backer Credits Enabled");
        var bossTitleStrVar = _controlFSM.AddStringVariable("Boss Title");

        FsmState roarState = _controlFSM.GetState("Roar")!;

        yield return new WaitUntil(() => AreaTitle.Instance);
        
        roarState.InsertActions(0,
            new SetFsmString {
                gameObject = new FsmOwnerDefault {
                    ownerOption = OwnerDefaultOption.SpecifyGameObject,
                    gameObject = AreaTitle.Instance.gameObject,
                },
                fsmName = "Area Title Control",
                variableName = "Sheet Name",
                setValue = $"Mods.{ElementiaPlugin.Id}",
                everyFrame = false,
            },
            new CheckBackerCreditsSetting {
                storeValue = backerCreditsEnabledBoolVar,
            },
            new ConvertBoolToString {
                boolVariable = backerCreditsEnabledBoolVar,
                stringVariable = bossTitleStrVar,
                trueString = "BAY_BLUE_ANGEL_BC",
                falseString = "BAY_BLUE_ANGEL",
            }
        );
        roarState.GetFirstActionOfType<DisplayBossTitle>()?.bossTitle = bossTitleStrVar;
    }

    private void BlockLensGrabWhileRespawning()
    {
        var noneEvent = FsmEvent.GetFsmEvent(string.Empty);
        var cancelLensGrabEvent = "CANCEL LENS GRAB";
        
        FsmBool isHeroHazardDeathBoolVar = _controlFSM.AddBoolVariable("Is Hero Hazard Death");
        FsmBool isHeroHazardRespawningBoolVar = _controlFSM.AddBoolVariable("Is Hero Hazard Respawning");
        FsmBool noneBoolVar = _controlFSM.AddBoolVariable("None");

        FsmState setLensGrabState = _controlFSM.GetState("Set Lens Grab")!;
        setLensGrabState.InsertActions(0,
            new GetHeroCStateEvent {
                VariableName = nameof(HeroControllerStates.hazardDeath),
                StoreValue = isHeroHazardDeathBoolVar,
                TrueEvent = noneEvent,
                FalseEvent = noneEvent,
                EveryFrame = false,
            },
            new GetHeroCStateEvent {
                VariableName = nameof(HeroControllerStates.hazardRespawning),
                StoreValue = isHeroHazardRespawningBoolVar,
                TrueEvent = noneEvent,
                FalseEvent = noneEvent,
                EveryFrame = false,
            },
            new BoolAnyTrue {
                boolVariables = [isHeroHazardDeathBoolVar, isHeroHazardRespawningBoolVar],
                sendEvent = FsmEvent.GetFsmEvent(cancelLensGrabEvent),
                storeResult = noneBoolVar,
                everyFrame = false,
            }
        );
        setLensGrabState.AddTransition(cancelLensGrabEvent, "Start Idle");
    }

    private void EnableSaltWaterOnBattleStart()
    {
        FsmState battleStartState = _controlFSM.GetState("Battle Start")!;
        foreach (var saltWater in FindObjectsByType<SaltWater>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(saltWater => saltWater.transform.parent.name == "Surface Water Region Control"))
        {
            battleStartState.AddAction(
                new SetSaltWaterActive {
                    Target = new FsmOwnerDefault {
                        ownerOption = OwnerDefaultOption.SpecifyGameObject,
                        gameObject = saltWater.gameObject,
                    },
                    Value = true,
                }
            );
        }
    }

    private void AddLavaParticles()
    {
        #region Dive Splash
        var ptLavaSplashObj = Instantiate(AssetManager.Get<GameObject>("Pt LavaSplash"), transform);
        ptLavaSplashObj.transform.SetLocalPositionY(-2);
        
        FsmState diveState = _controlFSM.GetState("Dive")!;
        FsmState diveSplashState = _controlFSM.GetState("Dive Splash")!;
        
        FsmState checkLavaDiveState = _controlFSM.AddState("Check Lava Dive");
        checkLavaDiveState.Position = new Rect(diveState.Position.position + new Vector2(-200, 100), diveState.position.size);
        var checkAngelModeActionDiveLava = new CheckAngelModeAction();
        checkLavaDiveState.AddActions(
            checkAngelModeActionDiveLava
        );
        checkLavaDiveState.AddTransition(FinishedEventName, diveSplashState.Name);

        FsmState diveLavaState = _controlFSM.CopyState(diveSplashState.Name, "Dive Lava");
        diveLavaState.Position = new Rect(checkLavaDiveState.Position.position + Vector2.up * 100, checkLavaDiveState.Position.size);
        diveLavaState.GetAction<PlayAudioEvent>(6)?.audioClip.Value = AssetManager.Get<AudioClip>("lavafall_hit_lava_04");
        // Remove Play ParticleEmitterChildren...
        diveLavaState.RemoveAction(7);
        // ...and replace with PlayParticleEmitter
        diveLavaState.InsertAction(7,
            new PlayParticleEmitter {
                gameObject = new FsmOwnerDefault {
                    ownerOption = OwnerDefaultOption.SpecifyGameObject,
                    gameObject = ptLavaSplashObj,
                },
                emit = 0,
                resetIfPlaying = false,
            }
        );
        diveLavaState.ChangeTransition(FinishedEventName, "Dived Underwater");
        checkAngelModeActionDiveLava.AddModeTransition(AngelMode.Magma, diveLavaState.Name);
        diveState.ChangeTransition("SPLASH", checkLavaDiveState.Name);
        #endregion
        
        #region Emerge Antic
        var ptLavaAnticObj = Instantiate(AssetManager.Get<GameObject>("Pt LavaAntic"), transform);

        FsmState emergeAnticState = _controlFSM.GetState("Emerge Antic")!;
        FsmState emergeState = _controlFSM.GetState("Emerge")!;
        
        FsmState checkEmergeLavaState = _controlFSM.AddState("Check Emerge Lava");
        checkEmergeLavaState.Position = new Rect(emergeAnticState.Position.position + new Vector2(-200, 100), emergeAnticState.position.size);
        var checkAngelModeActionEmergeLava = new CheckAngelModeAction();
        checkEmergeLavaState.AddActions(
            checkAngelModeActionEmergeLava
        );
        
        GameObject audioLoopLavaBubbleObj = Instantiate(AssetManager.Get<GameObject>("Audio Loop LavaBubble"), transform);
        GameObject audioLoopLavaRumbleObj = Instantiate(AssetManager.Get<GameObject>("Audio Loop LavaRumble"), transform);
        
        FsmState emergeLavaAnticState = _controlFSM.CopyState(emergeAnticState.Name, "Emerge Lava Antic");
        emergeLavaAnticState.Position = new Rect(checkEmergeLavaState.Position.position + Vector2.up * 100, checkEmergeLavaState.Position.size);
        // Remove Play ParticleEmitterChildren EmergeAntic Particles...
        emergeLavaAnticState.RemoveAction(2);
        // ...and replace with PlayParticleEmitterInState
        emergeLavaAnticState.InsertActions(2,
            new PlayParticleEmitterInState {
                gameObject = new FsmOwnerDefault {
                    ownerOption = OwnerDefaultOption.SpecifyGameObject,
                    gameObject = ptLavaAnticObj,
                }
            },
            new AudioPlayInState {
                gameObject = new FsmOwnerDefault {
                    ownerOption = OwnerDefaultOption.SpecifyGameObject,
                    gameObject = audioLoopLavaBubbleObj,
                },
                volume = 1,
            },
            new AudioPlayInState {
                gameObject = new FsmOwnerDefault {
                    ownerOption = OwnerDefaultOption.SpecifyGameObject,
                    gameObject = audioLoopLavaRumbleObj,
                },
                volume = 1,
            }
        );
        checkEmergeLavaState.AddTransition(FinishedEventName, emergeAnticState.Name);
        checkAngelModeActionEmergeLava.AddModeTransition(AngelMode.Magma, emergeLavaAnticState.Name);
        
        _controlFSM.ChangeTransition("Retry Emerge X", FinishedEventName, checkEmergeLavaState.Name);
        _controlFSM.ChangeTransition("Set Emerge Point", FinishedEventName, checkEmergeLavaState.Name);
        
        FsmState emergeLavaState = _controlFSM.CopyState(emergeState.Name, "Emerge Lava");
        emergeLavaState.Position = new Rect(emergeLavaAnticState.Position.position + Vector2.up * 100, emergeLavaAnticState.Position.size);
        emergeLavaState.GetAction<PlayAudioEvent>(1)?.audioClip.Value = AssetManager.Get<AudioClip>("enemy_death_in_lava");
        // Remove PlayParticleEmitter Pt Drip
        emergeLavaState.RemoveAction(11);
        // Remove PlayParticleEmitter Pt Emerge
        emergeLavaState.RemoveAction(10);
        // Remove PlayParticleEmitterChildren Splash Particles
        emergeLavaState.RemoveAction(2);
        emergeLavaState.ChangeTransition(FinishedEventName, "Emerge End");
        emergeLavaAnticState.ChangeTransition(FinishedEventName, emergeLavaState.Name);
        
        #endregion

    }

    private void AddElementalCommon()
    {
        var elementalEvent = "ELEMENTAL";
        
        FsmState setTelePosState = _controlFSM.GetState("Set Tele Pos")!;

        FsmState setElementalState = _controlFSM.CopyState("Set RapidShot", "Set Elemental");
        FsmState setTKState = _controlFSM.GetState("Set TK")!;
        setElementalState.Position = new Rect(setTKState.Position.position + Vector2.left * 200, setTKState.Position.size);
        setElementalState.GetAction<SetStringValue>(0)?.stringValue = elementalEvent;

        setElementalState.ChangeTransition(FinishedEventName, setTelePosState.Name);
        
        for (int phase = 1; phase <= 3; phase++)
        {
            var choiceState = _controlFSM.GetState($"Choice P{phase}");
            
            foreach (var sendRandomEvent in choiceState?.GetActionsOfType<SendRandomEventV4>())
            {
                sendRandomEvent.events = sendRandomEvent.events.Append(FsmEvent.GetFsmEvent(elementalEvent)).ToArray();
                sendRandomEvent.weights = sendRandomEvent.weights.Append(1).ToArray();
                sendRandomEvent.eventMax = sendRandomEvent.eventMax.Append(1).ToArray();
                sendRandomEvent.missedMax = sendRandomEvent.missedMax.Append(2).ToArray();
            }
        
            choiceState.AddTransition(elementalEvent, setElementalState.Name);
        }
        
        _checkAngelModeState = _controlFSM.AddState("Check Angel Mode");
        var lensGrabStatePos =  _controlFSM.GetState("Lens Grab")!.Position;
        _checkAngelModeState.Position = new Rect(lensGrabStatePos.position + Vector2.right * 200, lensGrabStatePos.size);
        _checkAngelModeState.AddActions(
            new SendEventByName {
                eventTarget = FsmEventTarget.Self,
                sendEvent = "STOP HEATSEEKERS",
                delay = 0,
                everyFrame = false,
            },
            new CheckAngelModeAction {
                everyFrame = false,
            }
        );
        
        FsmState castTypeState = _controlFSM.GetState("Cast Type")!;
        castTypeState.AddTransition(elementalEvent, _checkAngelModeState.Name);
    }
    
    private void AddElementalAttack(AngelMode mode, FsmState firstState, FsmState lastState)
    {
        _checkAngelModeState.GetFirstActionOfType<CheckAngelModeAction>()?.AddModeTransition(mode, firstState.Name);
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
        FsmState startZapsState = _controlFSM.CopyState("Cast", "Start Zaps");
        startZapsState.Position = new Rect(CheckAngelModeStateRect.position + new Vector2(-300, 300), CheckAngelModeStateRect.size);
        startZapsState.GetAction<Wait>(2)?.time.Value = 2;
        startZapsState.AddActions(
            new HutongGames.PlayMaker.Actions.ActivateAllChildren {
                gameObject = _arenaModifier.JellyZapsParent,
                activate = true,
            }
        );
        
        AddElementalAttack(AngelMode.Electric, startZapsState, startZapsState);
    }

    private void AddIceAttacks()
    {
        FsmGameObject lastSummonedCrystalObjVar = _controlFSM.AddGameObjectVariable("Last Summoned Crystal");
        var lastSummonedCrystalOwner = new FsmOwnerDefault {
            ownerOption = OwnerDefaultOption.SpecifyGameObject,
            gameObject = lastSummonedCrystalObjVar,
        };
        FsmGameObject driftersParentObjVar = _controlFSM.AddGameObjectVariable("Drifters Parent");
        driftersParentObjVar.Value = _arenaModifier.DriftersParent;
        
        FsmInt summonCrystalsCountIntVar = _controlFSM.AddIntVariable("Summon Crystals Count");
        FsmInt numDriftersIntVar  = _controlFSM.AddIntVariable("Num Drifters");
        
        var resummonEvent = "RESUMMON";
        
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
                lessThan = FsmEvent.GetFsmEvent(resummonEvent),
                everyFrame = false,
            }
        );

        summonCrystalState.AddTransition(FinishedEventName, checkSummonCountState.Name);
        checkSummonCountState.AddTransition(resummonEvent, summonCrystalState.Name);
        
        FsmState summonCrystalEndState = _controlFSM.AddState("Summon Crystals End");
        summonCrystalEndState.Position = new Rect(checkSummonCountState.Position.position + Vector2.up * 100, checkSummonCountState.Position.size);
        summonCrystalEndState.AddActions(
            new Wait {
                time = 1.5f,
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
        var bombRockPrefab = AssetManager.Get<GameObject>("DF Bomb Rock");
        throwBombsState.AddActions(
            new FlingObjectsFromGlobalPoolVel {
                gameObject = bombRockPrefab,
                spawnPoint = gameObject,
                position = _mouthOffset,
                spawnMin = 1,
                spawnMax = 1,
                speedMinX = -25,
                speedMaxX = -15,
                speedMinY = 10,
                speedMaxY = 20,
                originVariationX = 0,
                originVariationY = 0,
            },
            new FlingObjectsFromGlobalPoolVel {
                gameObject = bombRockPrefab,
                spawnPoint = gameObject,
                position = _mouthOffset,
                spawnMin = 1,
                spawnMax = 1,
                speedMinX = 15,
                speedMaxX = 25,
                speedMinY = 10,
                speedMaxY = 20,
                originVariationX = 0,
                originVariationY = 0,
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
        maxThrownBlobsIntVar.Value = 4;

        var rethrowEvent = "RETHROW";
        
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
        var chefMaggotBlobPrefab = AssetManager.Get<GameObject>("Chef Maggot Blob");
        throwMaggotBlobsState.AddActions(
            new SpawnObjectFromGlobalPool {
                gameObject = chefMaggotBlobPrefab,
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
                gameObject = chefMaggotBlobPrefab,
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
                lessThan = FsmEvent.GetFsmEvent(rethrowEvent),
                everyFrame = false,
            }
        );
        throwMaggotBlobsState.AddTransition(FinishedEventName, checkRethrowBlobsState.Name);
        checkRethrowBlobsState.AddTransition(rethrowEvent, throwMaggotBlobsState.Name);

        AddElementalAttack(AngelMode.Muck, startThrowMaggotBlobsState, checkRethrowBlobsState);
    }
    
    private void AddPlasmiumAttacks()
    {
        FsmState throwLifebloodState = _controlFSM.CopyState("Cast", "Throw Lifeblood");
        throwLifebloodState.Position = new Rect(CheckAngelModeStateRect.position + new Vector2(500, 300), CheckAngelModeStateRect.size);
        var lifebloodProjectilePrefab = AssetManager.Get<GameObject>("Lifeblood Projectile");
        throwLifebloodState.AddActions(
            new FlingObjectsFromGlobalPoolVelTime {
                gameObject = lifebloodProjectilePrefab,
                spawnPoint = gameObject,
                position = _mouthOffset,
                frequency = 0.2f,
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
                gameObject = lifebloodProjectilePrefab,
                spawnPoint = gameObject,
                position = _mouthOffset,
                frequency = 0.2f,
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
        var abyssVomitGlobPrefab =  AssetManager.Get<GameObject>("Abyss Vomit Glob");
        throwGlobsState.AddActions(
            new FlingObjectsFromGlobalPoolVelTime {
                gameObject = abyssVomitGlobPrefab,
                spawnPoint = gameObject,
                position = _mouthOffset,
                frequency = 0.2f,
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
                gameObject = abyssVomitGlobPrefab,
                spawnPoint = gameObject,
                position = _mouthOffset,
                frequency = 0.2f,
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
        
        var changeModeEvent = FsmEvent.GetFsmEvent("CHANGE MODE");
        var endEvent = FsmEvent.GetFsmEvent("END");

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
                sendRandomEvent.missedMax = sendRandomEvent.missedMax.Append(2).ToArray();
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