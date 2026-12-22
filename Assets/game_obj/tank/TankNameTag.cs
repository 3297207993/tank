using UnityEngine;

/// <summary>
/// 挂在坦克的名字标签上：跟随坦克车身，但不跟着车身旋转，始终水平显示在坦克下方。
/// </summary>
public class TankNameTag : MonoBehaviour
{
    public Transform target;
    //标签相对坦克中心的偏移，负值是坦克下方
    public float offsetY = -1.35f;

    void Awake()
    {
        if (target == null) target = transform.parent;
    }

    void LateUpdate()
    {
        SyncToTarget();
    }

    /// <summary>把标签摆到坦克正下方并保持水平。</summary>
    internal void SyncToTarget()
    {
        if (target == null) return;
        transform.position = target.position + new Vector3(0f, offsetY, 0f);
        transform.rotation = Quaternion.identity;
    }
}
