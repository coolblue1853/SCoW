using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
public class Player : MonoBehaviour
{
    Animator anime;
    float chInRommSize = 2.383215f;
    float runPower = 14f;
    Rigidbody2D rigid;
    Transform trans;
    bool coatCheckOn = false;
    bool coatCheckOff = false;
    // 신체 손상 이동 배율(LimbLoss.md 2-3). 0.2 초마다 갱신해 상태 로드를 매 프레임 하지 않는다. 끔이면 항상 1.
    float limbSpeed = 1f;
    float limbSpeedAt = -1f;
    // Use this for initialization
    void Start()
    {
        trans = gameObject.GetComponent<Transform>();
        rigid = gameObject.GetComponent<Rigidbody2D>();
        anime = gameObject.GetComponent<Animator>();
        // 결손 상태별 스프라이트 세트 교체(LIMB-1 L6). 끔·정상 상태에서는 아무것도 바꾸지 않는다.
        if (gameObject.GetComponent<LimbSpriteView>() == null)
        {
            gameObject.AddComponent<LimbSpriteView>();
        }
    }
    public void CheckChangeCoat()
    {
        anime.SetBool("Coat", false);
    }
    public void CheckChangeNomal()
    {
        // 애니메이션 이벤트가 Start 보다 먼저 올 수 있다(플레이어를 SetActive(true) 한 첫 프레임).
        if (anime == null)
        {
            anime = gameObject.GetComponent<Animator>();
        }
        anime.SetBool("Nomal", false);
    }
    // Update is called once per frame
    private void Update()
    {
        if (DataBaseManager.wearCoat == true && coatCheckOff == false)
        {

            coatCheckOn = false;
            coatCheckOff = true;
            anime.SetBool("IsChange", true);
            anime.SetBool("Coat", true);
        }
        if (DataBaseManager.wearCoat == false && coatCheckOn == false)
        {

            coatCheckOn = true;
            coatCheckOff = false;
            anime.SetBool("Nomal", true);
            anime.SetBool("IsChange", false);
        }
        if (UiGate.CanMove)
        {
            anime.SetBool("Dialog", false);
            RunWalkChanger();
            Move();
        }
        else
        {
            anime.SetBool("Dialog", true);
        }
        if (DataBaseManager.helplessness == true && runPower == 14f)
        {
            runPower = 9.8f;
        }
    }
    // 이 게임의 월드 이동은 입력 하나(방향키)뿐이고 달리기 키가 없다. 그 하나를 "달리기 입력"으로 보면
    // 달리기 가능(Normal)은 기존 속도 x SpeedFactor, 달리기 불가(B)는 걷기로 처리돼 x SpeedFactor, 빠른 걷기(A)는 정상 걷기 x SpeedFactor 로
    // 모두 같은 식이다. A 의 일반 걷기(WalkSlowMul)는 걷기 전용 입력이 생길 때 쓴다.
    float LimbSpeed()
    {
        if (limbSpeedAt < 0f || Time.unscaledTime - limbSpeedAt >= 0.2f)
        {
            limbSpeedAt = Time.unscaledTime;
            limbSpeed = GameRoot.Instance != null ? SCoW.Core.State.LimbRuntime.SpeedFactor(GameRoot.Instance.State) : 1f;
        }
        return limbSpeed;
    }
    void RunWalkChanger()
    {
        if (GameInput.MoveX > 0 || GameInput.MoveX < 0)
        {
            anime.SetFloat("move", 1);
        }
        else if (GameInput.MoveX == 0)
        {
            anime.SetFloat("move", 0);
        }
    }
    void Move()
    {
        Vector3 moveVelocity = Vector3.zero;
        if (GameInput.MoveX < 0)
        {
            DataBaseManager.workSound = true;
            moveVelocity = Vector3.left;
            transform.localScale = new Vector3(-chInRommSize, chInRommSize, 1);
            //X값 스케일을 -1로 주어 좌우반전
        }
        else if (GameInput.MoveX > 0)
        {
            DataBaseManager.workSound = true;
            moveVelocity = Vector3.right;
            transform.localScale = new Vector3(chInRommSize, chInRommSize, 1);
            //X값 스케일을 1로 주어 다시 원위치 
        }
        else
        {
            DataBaseManager.workSound = false;
        }
        transform.position += moveVelocity * runPower * LimbSpeed() * Time.deltaTime;
    }
}