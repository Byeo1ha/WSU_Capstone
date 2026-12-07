using System;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using UnityEngine;

public class Act6Script : MonoBehaviour
{
    [Header("기본")]
    [SerializeField] private CutsceneDialogue dialogue;
    [SerializeField] private CutsceneCamera cutsceneCamera;
    [SerializeField] private CutsceneCameraZoom cameraZoom;
    [SerializeField] private CutsceneCameraShake cameraShake;
    [SerializeField] private StageClear stageClear;
    
    [Header("배우")]
    [SerializeField] private CutsceneActor player;
    [SerializeField] private CutsceneActor boss;

    [Header("기타")]
    [SerializeField] private Transform playerPoint;
    [SerializeField] private Transform cameraPoint;
    [SerializeField] private CutSceneSkip cutSceneSkip;
    [SerializeField] private CanvasGroup fadeScreen; 

    [Header("배경")]
    [SerializeField] private GameObject originalBg;
    [SerializeField] private GameObject changeBg;

    private Animator playerAnim;

    private void Start()
    {
        playerAnim = player.GetComponent<Animator>();
        ScriptStart().Forget();
    }

    private async UniTask ScriptStart()
    {
        changeBg.SetActive(false);
        fadeScreen.alpha = 0f;
        await UniTask.Delay(TimeSpan.FromSeconds(1f));

        await dialogue.ShowAsync();
        await dialogue.ShowLineAsync(player.Speaker, PortraitSide.Left,
            "헉...헉....");
        await dialogue.ShowLineAsync(player.Speaker, PortraitSide.Left,
            "이브가 기다리고 있을꺼야.");
        await dialogue.ShowLineAsync(player.Speaker, PortraitSide.Left,
            "서두르자..!");
        await dialogue.HideAsync();

        await fadeScreen.DOFade(1f, 0.5f);

        originalBg.SetActive(false);
        changeBg.SetActive(true);

        await UniTask.Delay(TimeSpan.FromSeconds(1f));

        _ = fadeScreen.DOFade(0f, 0.5f);

        MovePlayerAsync().Forget();
        cutsceneCamera.SetMoveSpeed(1.5f);
        cutsceneCamera.FocusAsync(cameraPoint).Forget();

        await UniTask.Delay(TimeSpan.FromSeconds(0.5f));

        await dialogue.ShowAsync();
        await dialogue.ShowLineAsync(player.Speaker, PortraitSide.Left,
            "저건... 나?");
        await dialogue.ShowLineAsync(boss.Speaker, PortraitSide.Right,
            "비켜. 시간 없어.");
        await dialogue.ShowLineAsync(player.Speaker, PortraitSide.Left,
            "내 말투를 흉내 내고 있는건가?");
        await dialogue.ShowLineAsync(boss.Speaker, PortraitSide.Right,
            "이브를 찾으러 가야해...");
        await dialogue.ShowLineAsync(player.Speaker, PortraitSide.Left,
            "알면 그 자리에서 그만 비켜!!");
        await dialogue.ShowLineAsync(boss.Speaker, PortraitSide.Right,
            "...그만");
        cameraShake.Shake(0.2f, 0.2f);
        await dialogue.ShowLineAsync(boss.Speaker, PortraitSide.Right,
            "비켜!!");
        await dialogue.HideAsync();

        await UniTask.Delay(TimeSpan.FromSeconds(0.5f));

        if (cutSceneSkip.StageLoadingStart) return;

        stageClear.EventStart();
    }

    private async UniTask MovePlayerAsync()
    {
        playerAnim.SetBool("isWalk", true);
        await player.MoveXAsync(playerPoint.position.x, 3f);

        if (playerAnim != null)
        {
            playerAnim.SetBool("isWalk", false);
        }
    }
}
