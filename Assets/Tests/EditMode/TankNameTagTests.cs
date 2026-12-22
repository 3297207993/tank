using NUnit.Framework;
using UnityEngine;

/// <summary>
/// TankNameTag：名字标签始终水平贴在坦克正下方，不随车身旋转。
/// </summary>
public class TankNameTagTests
{
    GameObject tankObject;
    GameObject tagObject;

    [TearDown]
    public void TearDown()
    {
        if (tagObject != null) Object.DestroyImmediate(tagObject);
        if (tankObject != null) Object.DestroyImmediate(tankObject);
    }

    [Test]
    public void SyncToTarget_PlacesLabelBelowTank_EvenWhenTankRotated()
    {
        tankObject = new GameObject("Tank");
        tankObject.transform.position = new Vector3(3f, 4f, 0f);
        tankObject.transform.rotation = Quaternion.Euler(0f, 0f, 90f);

        tagObject = new GameObject("NameTag");
        tagObject.transform.SetParent(tankObject.transform, false);
        var tag = tagObject.AddComponent<TankNameTag>();
        tag.target = tankObject.transform;
        tag.offsetY = -1.15f;

        tag.SyncToTarget();

        Assert.That(Vector3.Distance(new Vector3(3f, 2.85f, 0f), tagObject.transform.position), Is.LessThan(0.0001f));
        Assert.That(Quaternion.Angle(Quaternion.identity, tagObject.transform.rotation), Is.LessThan(0.0001f));
    }
}
