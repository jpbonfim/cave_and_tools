using UnityEngine;

public abstract class Weapon : MonoBehaviour
{
    public string weaponName = "Weapon";
    public float cooldown = 0.6f;
    protected float lastUseTime = -999f;

    public virtual bool CanUse()
    {
        return Time.time >= lastUseTime + cooldown;
    }

    public abstract void Use(); // implementado por subclasses

    protected void MarkUsed()
    {
        lastUseTime = Time.time;
    }
}
