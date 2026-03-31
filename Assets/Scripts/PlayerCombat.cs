using UnityEngine;

public class PlayerCombat : MonoBehaviour
{
    public Weapon currentWeapon;
    PlayerControls controls;

    void Awake()
    {
        controls = new PlayerControls();
        controls.Player.Attack.performed += ctx => OnAttack();
    }

    void OnEnable() => controls.Enable();
    void OnDisable() => controls.Disable();

    void OnAttack()
    {
        if (currentWeapon == null)
        {
            Debug.LogError("[PlayerCombat] No weapon assigned!");
            return;
        }
        currentWeapon.Use();
    }

    public void EquipWeapon(Weapon w)
    {
        currentWeapon = w;
    }
}
