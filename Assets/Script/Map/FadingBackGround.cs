using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using UnityEngine.SceneManagement;
public class FadingBackGround : MonoBehaviour
{
    public GameObject backgroundOb;
    public Image backGroundImg;
    public GameObject castIn;
    public Image castInBackground;
    public GameObject castOut;
    public Image castOutBackground;
    public void GoToMain()
    {
        DataBaseManager.ResetData();
        SceneRouter.Go(SceneIds.Insert);
    }
    public GameObject demoEndBack;
    public Image demoEndBackGround;
    public GameObject endMenu;
    private void EndDemo()
    {
        endMenu.SetActive(true);
    }
    Sequence mySequence;
    Sequence mySequence2;

    public void FadeInOut()
    {
        StartCoroutine(FadeInOutIEnumerator());
    }
    IEnumerator FadeInOutIEnumerator()
    {
        backgroundOb.SetActive(true);
        mySequence = DOTween.Sequence()
        .Append(backGroundImg.DOFade(1, 1f).SetAutoKill());
        yield return mySequence.WaitForCompletion();
        mySequence2 = DOTween.Sequence()
        .SetDelay(1f)
        .Append(backGroundImg.DOFade(0, 1f).SetAutoKill());
        yield return mySequence2.WaitForCompletion();
        DataBaseManager.isDirecting = false;
        backgroundOb.SetActive(false);
    }
    public void FadeIn()
    {
        backgroundOb.SetActive(true);
        mySequence = DOTween.Sequence()
        .Append(backGroundImg.DOFade(1, 1f).SetAutoKill());
    }
    public void FadeOut()
    {
        StartCoroutine(FadeOutIEnumerator());
    }
    IEnumerator FadeOutIEnumerator()
    {
        mySequence2 = DOTween.Sequence()
        .SetDelay(1.5f)
        .Append(backGroundImg.DOFade(0, 1f).SetAutoKill());
        yield return mySequence2.WaitForCompletion();
        DataBaseManager.isDirecting = false;
        backgroundOb.SetActive(false);

    }
    private static FadingBackGround instance = null;
    private void Awake()
    {
        if (null == instance)
        {
            instance = this; // P15c: Main 씬 비루트 오브젝트라 DDOL 이 원래 효과가 없어 Persist.Keep 호출 제거(동작 불변)
        }
        else
        {
            Destroy(this.gameObject);
        }
    }

    //게임 매니저 인스턴스에 접근할 수 있는 프로퍼티. static이므로 다른 클래스에서 맘껏 호출할 수 있다.
    public static FadingBackGround Instance
    {
        get
        {
            if (null == instance)
            {
                return null;
            }
            return instance;
        }
    }
}
