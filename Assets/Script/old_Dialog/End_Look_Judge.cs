using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
public class End_Look_Judge : MonoBehaviour
{
    public GameObject checker;
    public GameObject endBackOb;
    public GameObject lookBackOb;
    public GameObject judgeBackOb;
    public GameObject keywordBackOb;
    public Image endBack;
    public Image lookBack;
    public Image judgeBack;
    public Image keywordBack;
    public GameObject end;
    public GameObject look;
    public GameObject judge;
    public GameObject keyword;

    private bool previousState;

    private void Reset()
    {
        RuntimeState.isSelect = false;
        end.SetActive(true);
        look.SetActive(true);
    
        RuntimeState.nowSelecter = "End";
        endBack.DOFade(1, 0.00001f).SetAutoKill();
        lookBack.DOFade(0, 0.00001f).SetAutoKill();
    }
    public void Active()
    {
        checker.SetActive(true);
    }
    public void DaveRandActive()
    {
        RuntimeState.isKeyword = true;
        keywordBack.DOFade(0, 0.00001f).SetAutoKill();
        keywordBackOb.SetActive(true);
        keyword.SetActive(true);
    }
    public void Inactive()
    {
        checker.SetActive(false);
        lookBack.DOFade(0, 0.00001f).SetAutoKill();
        keywordBack.DOFade(0, 0.00001f).SetAutoKill();
        judgeBack.DOFade(0, 0.00001f).SetAutoKill();
        judgeBackOb.SetActive(false);
        keywordBackOb.SetActive(false);
        judge.SetActive(false);
        keyword.SetActive(false);
    }
    /// <summary>선택 행이 떠 있고 키워드 칸이 열려 있는가(Present 로 Picker 를 바로 열 수 있는 상태).</summary>
    public bool CanPresentKeyword
    {
        get { return checker != null && checker.activeSelf && !RuntimeState.isSelect && keyword != null && keyword.activeSelf; }
    }

    /// <summary>선택 행의 하이라이트를 키워드 칸으로 옮긴다(Present 직행용).</summary>
    public void HighlightKeywordRow()
    {
        RuntimeState.nowSelecter = "Keyword";
        endBack.DOFade(0, 0.00001f).SetAutoKill();
        lookBack.DOFade(0, 0.00001f).SetAutoKill();
        judgeBack.DOFade(0, 0.00001f).SetAutoKill();
        keywordBack.DOFade(1, 0.00001f).SetAutoKill();
    }
    public void OnEnd()
    {
        RuntimeState.nowSelecter = "End";
    }
    public void OffEnd()
    {
        RuntimeState.nowSelecter = "End";
    }
    public void OnLook()
    {
        RuntimeState.nowSelecter = "Look";
    }
    public void OffLook()
    {
        RuntimeState.nowSelecter = "End";
    }
    public void OnJudge()
    {
        RuntimeState.nowSelecter = "Judge";
    }
    public void OffJudge()
    {
        RuntimeState.nowSelecter = "End";
    }
    public void OnKey()
    {
        RuntimeState.nowSelecter = "Keyword";
    }
    public void OffKey()
    {
        RuntimeState.conntectMouse = false;
    }

    // ---- 마우스 클릭(선택 행 버튼의 onClick 지속 호출 대상, 씬이 이 이름으로 걸려 있다) ----
    // 예전엔 이 메서드들이 없어 클릭이 조용히 버려졌다(E·패드 A 만 동작). 클릭은 그 행을 고른 뒤 확정 신호를 한 번 남기고,
    // Intel_ObtoUI 가 E 와 똑같이 처리한다(오브젝트별 Update 순서와 무관하게 이번·다음 프레임 안에 소비).

    private static int rowClickFrame = -10;

    /// <summary>선택 행 버튼을 마우스로 눌렀다(이번·직전 프레임). E·패드 A 와 같은 확정으로 취급한다.</summary>
    public static bool RowClickDown { get { return Time.frameCount - rowClickFrame <= 1; } }

    public static void ConsumeRowClick()
    {
        rowClickFrame = -10;
    }

    private static void ClickRow(string row)
    {
        RuntimeState.nowSelecter = row;
        rowClickFrame = Time.frameCount;
    }
    public void EndButton()
    {
        ClickRow("End");
    }
    public void LookButton()
    {
        ClickRow("Look");
    }
    public void JudgeButton()
    {
        ClickRow("Judge");
    }
    public void KeyButton()
    {
        ClickRow("Keyword");
    }
    void DialogSetter()
    {
        if (checker.gameObject.activeSelf == true && RuntimeState.isSelect == false)
        {
            if (GameInput.PageNextDown)
            {
                if (endBack.color.a > 0)
                {
                    RuntimeState.nowSelecter = "Look";
                    endBack.DOFade(0, 0.00001f).SetAutoKill();
                    lookBack.DOFade(1, 0.00001f).SetAutoKill();
                    judgeBack.DOFade(0, 0.00001f).SetAutoKill();
                    keywordBack.DOFade(0, 0.00001f).SetAutoKill();

                }
                else if (lookBack.color.a > 0)
                {
                    if (RuntimeState.isJudge == true)
                    {
                        RuntimeState.nowSelecter = "Judge";
                        endBack.DOFade(0, 0.00001f).SetAutoKill();
                        lookBack.DOFade(0, 0.00001f).SetAutoKill();
                        judgeBack.DOFade(1, 0.00001f).SetAutoKill();
                        keywordBack.DOFade(0, 0.00001f).SetAutoKill();
                    }
                    else if (RuntimeState.isKeyword == true)
                    {
                        RuntimeState.nowSelecter = "Keyword";
                        endBack.DOFade(0, 0.00001f).SetAutoKill();
                        lookBack.DOFade(0, 0.00001f).SetAutoKill();
                        judgeBack.DOFade(0, 0.00001f).SetAutoKill();
                        keywordBack.DOFade(1, 0.00001f).SetAutoKill();
                    }
                    else
                    {
                        RuntimeState.nowSelecter = "End";
                        endBack.DOFade(1, 0.00001f).SetAutoKill();
                        lookBack.DOFade(0, 0.00001f).SetAutoKill();
                        judgeBack.DOFade(0, 0.00001f).SetAutoKill();
                        keywordBack.DOFade(0, 0.00001f).SetAutoKill();
                    }


                }
                else if (judgeBack.color.a > 0)
                {
                    if (RuntimeState.isKeyword == true)
                    {
                        RuntimeState.nowSelecter = "Keyword";
                        endBack.DOFade(0, 0.00001f).SetAutoKill();
                        lookBack.DOFade(0, 0.00001f).SetAutoKill();
                        judgeBack.DOFade(0, 0.00001f).SetAutoKill();
                        keywordBack.DOFade(1, 0.00001f).SetAutoKill();
                    }
                    else
                    {
                        RuntimeState.nowSelecter = "End";
                        endBack.DOFade(1, 0.00001f).SetAutoKill();
                        lookBack.DOFade(0, 0.00001f).SetAutoKill();
                        judgeBack.DOFade(0, 0.00001f).SetAutoKill();
                        keywordBack.DOFade(0, 0.00001f).SetAutoKill();
                    }

                }
                else if (keywordBack.color.a > 0)
                {
                    RuntimeState.nowSelecter = "End";
                    endBack.DOFade(1, 0.00001f).SetAutoKill();
                    lookBack.DOFade(0, 0.00001f).SetAutoKill();
                    judgeBack.DOFade(0, 0.00001f).SetAutoKill();
                    keywordBack.DOFade(0, 0.00001f).SetAutoKill();

                }
            }
            if (GameInput.PagePrevDown)
            {
                if (endBack.color.a > 0)
                {
                    if (RuntimeState.isKeyword == true)
                    {
                        RuntimeState.nowSelecter = "Keyword";
                        endBack.DOFade(0, 0.00001f).SetAutoKill();
                        lookBack.DOFade(0, 0.00001f).SetAutoKill();
                        judgeBack.DOFade(0, 0.00001f).SetAutoKill();
                        keywordBack.DOFade(1, 0.00001f).SetAutoKill();
                    }
                    else if (RuntimeState.isJudge == true)
                    {
                        RuntimeState.nowSelecter = "Judge";
                        endBack.DOFade(0, 0.00001f).SetAutoKill();
                        lookBack.DOFade(0, 0.00001f).SetAutoKill();
                        judgeBack.DOFade(1, 0.00001f).SetAutoKill();
                        keywordBack.DOFade(0, 0.00001f).SetAutoKill();
                    }
                    else
                    {
                        RuntimeState.nowSelecter = "Look";
                        endBack.DOFade(0, 0.00001f).SetAutoKill();
                        lookBack.DOFade(1, 0.00001f).SetAutoKill();
                        judgeBack.DOFade(0, 0.00001f).SetAutoKill();
                        keywordBack.DOFade(0, 0.00001f).SetAutoKill();
                    }


                }
                else if (lookBack.color.a > 0)
                {
                    RuntimeState.nowSelecter = "End";
                    endBack.DOFade(1, 0.00001f).SetAutoKill();
                    lookBack.DOFade(0, 0.00001f).SetAutoKill();
                    judgeBack.DOFade(0, 0.00001f).SetAutoKill();
                    keywordBack.DOFade(0, 0.00001f).SetAutoKill();


                }
                else if (judgeBack.color.a > 0)
                {
                    RuntimeState.nowSelecter = "Look";
                    endBack.DOFade(0, 0.00001f).SetAutoKill();
                    lookBack.DOFade(1, 0.00001f).SetAutoKill();
                    judgeBack.DOFade(0, 0.00001f).SetAutoKill();
                    keywordBack.DOFade(0, 0.00001f).SetAutoKill();

                }
                else if (keywordBack.color.a > 0)
                {

                    if (RuntimeState.isJudge == true)
                    {
                        RuntimeState.nowSelecter = "Judge";
                        endBack.DOFade(0, 0.00001f).SetAutoKill();
                        lookBack.DOFade(0, 0.00001f).SetAutoKill();
                        judgeBack.DOFade(1, 0.00001f).SetAutoKill();
                        keywordBack.DOFade(0, 0.00001f).SetAutoKill();
                    }
                    else
                    {
                        RuntimeState.nowSelecter = "Look";
                        endBack.DOFade(0, 0.00001f).SetAutoKill();
                        lookBack.DOFade(1, 0.00001f).SetAutoKill();
                        judgeBack.DOFade(0, 0.00001f).SetAutoKill();
                        keywordBack.DOFade(0, 0.00001f).SetAutoKill();
                    }

                }
            }
        }
        else if (RuntimeState.isSelect == true)
        {
        }
    }

    // Update is called once per frame
    void Update()
    {
        if (checker.gameObject.activeSelf && !previousState)
        {
            Reset();
        }

        previousState = checker.gameObject.activeSelf;
        DialogSetter();
    }

    private static End_Look_Judge instance = null;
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
    public static End_Look_Judge Instance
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