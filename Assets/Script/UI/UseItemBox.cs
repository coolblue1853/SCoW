using SCoW.Core.Ui;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
public class UseItemBox : MonoBehaviour
{
    Image imageComponent;
    public Sprite bandages;
    public Sprite firstaidkit;
    public Sprite painkillers;
    public Sprite none;
    public GameObject useUI;
    public GameObject sisUI;
    public TextMeshProUGUI useUITet;
    private void Start()
    {
        imageComponent = this.GetComponent<Image>();
    }
    public void ClickYes()
    {
        if (DataBaseManager.isDebuffDrugPhobia != true)
        {
            UiGate.Remove(PanelKind.Inventory);
            useUI.SetActive(false);
            sisUI.SetActive(false);
            if (RuntimeState.nowItem == "First aid kit")
            {
                Rollet.Instance.SetRollet("Fabian : Medicines", "Medicine+20", DataBaseManager.medicinePoint + 20, "Item");
            }
            else if (RuntimeState.nowItem == "Bandages")
            {
                Rollet.Instance.SetRollet("Fabian : Medicines", "Medicine+20", DataBaseManager.medicinePoint + 20, "Item");
            }
            else if (RuntimeState.nowItem == "Painkillers")
            {
                int Heal = Random.Range(1, 4) * 5;
                if ((DataBaseManager.san - DataBaseManager.nowSan) < Heal)
                {
                    Heal = DataBaseManager.san - DataBaseManager.nowSan;
                }
                BillowUIManager.Instance.SanUp(Heal);
                DataBaseManager.painkillers -= 1;
            }
        }
    }
    // Main 씬 UseUI/NoButton 의 onClick 이 가리키는 메서드(11-29 이름 정리 때 코드에서 빠져 클릭이 버려지던 것). 사용 확인창을 닫는다.
    public void CloseUseUI()
    {
        if (useUI != null)
        {
            useUI.SetActive(false);
        }
    }
    public void OpenUseUI()
    {
        ClickYes();
    }
    // Update is called once per frame
    void Update()
    {
        if (RuntimeState.nowItem == "Bandages" && DataBaseManager.bandages > 0)
        {
            imageComponent.sprite = bandages;
        }
        else if (RuntimeState.nowItem == "First aid kit" && DataBaseManager.firstaidkit > 0)
        {
            imageComponent.sprite = firstaidkit;
        }
        else if (RuntimeState.nowItem == "Painkillers" && DataBaseManager.painkillers > 0)
        {
            imageComponent.sprite = painkillers;
        }
        else
        {
            imageComponent.sprite = none;
        }
    }
}

