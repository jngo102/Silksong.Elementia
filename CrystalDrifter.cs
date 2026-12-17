using System.Collections;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using Silksong.FsmUtil;
using UnityEngine;

namespace Elementia;

public class CrystalDrifter : MonoBehaviour
{
    private const float ShiftY = 10;
    private const float ShiftZ = 20;

    internal static string SummonEventName = "SUMMON";
    
    private void Awake()
    {
        Destroy(GetComponent<AmbientSway>());
        ModifyControlFSM();
    }

    private void ModifyControlFSM()
    {
        PlayMakerFSM ctrlFSM = gameObject.LocateMyFSM("Control");

        var spriteOwner = new FsmOwnerDefault {
            ownerOption = OwnerDefaultOption.SpecifyGameObject,
            gameObject = transform.Find("Sprite").gameObject,
        };

        var noneFloatVar = new FsmFloat("") {
            UseVariable = true,
        };

        FsmGameObject ptBrokenObjVar = ctrlFSM.GetGameObjectVariable("Pt Broken");
        FsmGameObject heroObjVar = ctrlFSM.AddGameObjectVariable("Hero");

        FsmVector2 initialPosVec2Var = ctrlFSM.AddVector2Variable("Initial Pos");
        initialPosVec2Var.Value = transform.position;
        FsmVector2 summonPosVec2Var = ctrlFSM.AddVector2Variable("Summon Pos");
        
        FsmState anticState = ctrlFSM.GetState("Antic");

        var ownerDefault = new FsmOwnerDefault();
        
        FsmState activateState = ctrlFSM.AddState("Activate");
        activateState.Position = new Rect(anticState.Position.position + new Vector2(100, -100), anticState.Position.size); 
        activateState.AddActions(
            new SetCollider {
                gameObject = ownerDefault,
                active = true,
                resetOnExit = false,
            },
            new Tk2dSpriteSetColor {
                gameObject = spriteOwner,
                color = Color.white,
                everyframe = false,
            }
        );
        activateState.AddTransition(FsmEvent.Finished.Name, anticState.Name);
        
        FsmState flyInState = ctrlFSM.AddState("Fly In");
        flyInState.Position = new Rect(activateState.Position.position + Vector2.down * 100, activateState.Position.size);
        flyInState.AddActions(
            new Tk2dPlayAnimation {
                gameObject = spriteOwner,
                animLibName = "",
                clipName = "Fly",
            },
            new Translate {
                gameObject = ownerDefault,
                vector = new FsmVector3("") {
                    UseVariable = true,
                },
                x = 0,
                y = ShiftY,
                z = ShiftZ,
                space = Space.World,
                perSecond = false,
                everyFrame = false,
                lateUpdate = false,
                fixedUpdate = false,
            },
            new GetHero {
                storeResult = heroObjVar,
            },
            new FaceObjectV2 {
                objectA = ownerDefault,
                objectB = heroObjVar,
                spriteFacesRight = false,
                playNewAnimation = false,
                newAnimationClip = "",
                resetFrame = false,
                everyFrame = false,
                pauseBetweenTurns = 0.5f,
            },
            new SetMeshRenderer {
                gameObject = spriteOwner,
                active = true,
            },
            new AnimatePositionBy {
                gameObject = ownerDefault,
                shiftBy = new Vector3(0, -ShiftY, -ShiftZ),
                time = 0.75f,
                speed = noneFloatVar,
                delay = noneFloatVar,
                easeType = EaseFsmAction.EaseType.easeOutSine,
                reverse = false,
                finishEvent = FsmEvent.Finished,
                realTime = false,
            },
            new Tk2dSpriteTweenColor {
                gameObject = spriteOwner,
                color = Color.white,
                duration = 0.75f,
            }
        );
        flyInState.AddTransition(FsmEvent.Finished.Name, activateState.Name);
        
        FsmState setSummonedState = ctrlFSM.AddState("Set Summoned");
        setSummonedState.Position = new Rect(flyInState.Position.position + Vector2.down * 100, flyInState.Position.size);
        setSummonedState.AddActions(
            new RandomVector2 {
                  Start = Vector2.one * -2,
                  End = Vector2.one * 2,
                  StoreResult = summonPosVec2Var,
                  EveryFrame = false,
            },
            new Vector2Add {
                vector2Variable = summonPosVec2Var,
                addVector = initialPosVec2Var,
                everyFrame = false,
                perSecond = false,
            },
            new SetPosition2d {
                gameObject = ownerDefault,
                vector = summonPosVec2Var,
                x = noneFloatVar,
                y = noneFloatVar,
                space = Space.World,
                everyFrame = false,
                lateUpdate = false,
            },
            new WaitRandom {
                timeMin = 0,
                timeMax = 0.2f,
                finishEvent = FsmEvent.Finished,
                realTime = false,
            }
        );
        
        FsmState flyInReadyState = ctrlFSM.AddState("Fly In Ready");
        flyInReadyState.Position = new Rect(setSummonedState.Position.position + Vector2.down * 100, setSummonedState.Position.size);
        flyInReadyState.AddActions(
            new SetMeshRenderer {
                gameObject = spriteOwner,
                active = false,
            },
            new SetCollider {
                gameObject = ownerDefault,
                active = false,
                resetOnExit = false,
            },
            new Tk2dSpriteSetColor {
                gameObject = spriteOwner,
                color = new Color(0, 0, 0, 0),
                everyframe = false,
            },
            new StopParticleEmittersInChildren {
                gameObject = new FsmOwnerDefault {
                    ownerOption = OwnerDefaultOption.SpecifyGameObject,
                    gameObject = ptBrokenObjVar,
                }
            }
        );
        setSummonedState.AddTransition(FsmEvent.Finished.Name, flyInState.Name);
        flyInReadyState.AddTransition(SummonEventName, setSummonedState.Name);
        
        var spikeBreakState = ctrlFSM.GetState("Spike Break");
        // spikeBreakState.GetAction<Wait>(2).time = 4;
        spikeBreakState.ChangeTransition(FsmEvent.Finished.Name, flyInReadyState.Name);

        ctrlFSM.AddGlobalTransition("SUMMONABLE", flyInReadyState.Name);
        
        ctrlFSM.Fsm.StartState = flyInReadyState.Name;
        //ctrlFSM.Init();
        
        // StartCoroutine(SetStateWaitFor(flyInReadyState, idleState));
    }

    private IEnumerator SetStateWaitFor(FsmState targetState, FsmState waitForState)
    {
        var targetFSM = targetState.Fsm;
        
        Log.Info("Wait until state is " + waitForState.Name);
        
        yield return new WaitUntil(() => targetFSM.ActiveStateName == waitForState.Name);
        
        Log.Info("Set state to " + targetState.Name);
        
        targetFSM.SetState(targetState.Name);
    }
}