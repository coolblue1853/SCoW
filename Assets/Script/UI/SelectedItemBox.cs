using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
public class SelectedItemBox : MonoBehaviour
{
    Image imageComponent;
    public Sprite shotgun;
    public Sprite rifle;
    public Sprite revolver;
    public Sprite smallPistol;
    public Sprite bat;
    public Sprite axe;
    public Sprite molotov;
    public Sprite dagger;
    public Sprite none;
    public Sprite pistolAmmo;
    public Sprite rifleAmmo;
    public Sprite shotgunAmmo;
    private void Start()
    {
        imageComponent = this.GetComponent<Image>();
    }

    void Update()
    {
        if (RuntimeState.nowItem == "Shotgun")
        {
            imageComponent.sprite = shotgun;
        }
        else if (RuntimeState.nowItem == "Rifle")
        {
            imageComponent.sprite = rifle;
        }
        else if (RuntimeState.nowItem == "Revolver")
        {
            imageComponent.sprite = revolver;
        }
        else if (RuntimeState.nowItem == "SmallPistol")
        {
            imageComponent.sprite = smallPistol;
        }
        else if (RuntimeState.nowItem == "Bat")
        {
            imageComponent.sprite = bat;
        }
        else if (RuntimeState.nowItem == "Axe")
        {
            imageComponent.sprite = axe;
        }
        else if (RuntimeState.nowItem == "Molotov")
        {
            imageComponent.sprite = molotov;
        }
        else if (RuntimeState.nowItem == "Dagger")
        {
            imageComponent.sprite = dagger;
        }
        else if (RuntimeState.nowItem == "PistolAmmo")
        {
            imageComponent.sprite = pistolAmmo;
        }
        else if (RuntimeState.nowItem == "RifleAmmo")
        {
            imageComponent.sprite = rifleAmmo;
        }
        else if (RuntimeState.nowItem == "ShotgunAmmo")
        {
            imageComponent.sprite = shotgunAmmo;
        }
        else
        {
            imageComponent.sprite = none;
        }
    }
}
