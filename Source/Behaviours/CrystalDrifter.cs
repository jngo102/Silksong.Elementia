using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using Silksong.FsmUtil;
using UnityEngine;

namespace Elementia;

/// <summary>
/// Modifies a Mnemonid to be an environmental hazard in Elementia's arena.
/// </summary>
public class CrystalDrifter : MonoBehaviour
{
    private const float ShiftY = 10;
    private const float ShiftZ = 20;

    private PlayMakerFSM _controlFSM;

    internal const string SummonEventName = "SUMMON";
    private const string SummonableEventName = "SUMMONABLE";
    
    private void Awake()
    {
        Destroy(GetComponent<AmbientSway>());
        ModifyControlFSM();
    }

    private void ModifyControlFSM()
    {
        _controlFSM = gameObject.LocateMyFSM("Control");

        var spriteOwner = new FsmOwnerDefault {
            ownerOption = OwnerDefaultOption.SpecifyGameObject,
            gameObject = transform.Find("Sprite").gameObject,
        };

        var noneFloatVar = new FsmFloat(string.Empty) {
            UseVariable = true,
        };

        FsmGameObject ptBrokenObjVar = _controlFSM.GetGameObjectVariable("Pt Broken");
        FsmGameObject heroObjVar = _controlFSM.AddGameObjectVariable("Hero");

        FsmVector2 initialPosVec2Var = _controlFSM.AddVector2Variable("Initial Pos");
        initialPosVec2Var.Value = transform.position;
        FsmVector2 summonPosVec2Var = _controlFSM.AddVector2Variable("Summon Pos");
        
        FsmState anticState = _controlFSM.GetState("Antic")!;

        var ownerDefault = new FsmOwnerDefault();
        
        FsmState activateState = _controlFSM.AddState("Activate");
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
        
        FsmState flyInState = _controlFSM.AddState("Fly In");
        flyInState.Position = new Rect(activateState.Position.position + Vector2.down * 100, activateState.Position.size);
        flyInState.AddActions(
            new Tk2dPlayAnimation {
                gameObject = spriteOwner,
                animLibName = string.Empty,
                clipName = "Fly",
            },
            new Translate {
                gameObject = ownerDefault,
                vector = new FsmVector3(string.Empty) {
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
                newAnimationClip = string.Empty,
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
                time = 0.5f,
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
        
        FsmState setSummonedState = _controlFSM.AddState("Set Summoned");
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
                timeMax = 0.25f,
                finishEvent = FsmEvent.Finished,
                realTime = false,
            }
        );
        
        FsmState flyInReadyState = _controlFSM.AddState("Fly In Ready");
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
        
        var spikeBreakState = _controlFSM.GetState("Spike Break");
        spikeBreakState.GetFirstActionOfType<Wait>().time.Value = 1;
        spikeBreakState.ChangeTransition(FsmEvent.Finished.Name, flyInReadyState.Name);

        _controlFSM.AddGlobalTransition(SummonableEventName, flyInReadyState.Name);
    }

    private void Start()
    {
        _controlFSM.SetState("Fly In Ready");
    }
}