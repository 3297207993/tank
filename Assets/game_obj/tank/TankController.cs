using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

public class TankController : NetworkBehaviour
{
    public GameObject turret;
    public GameObject bullet;
    public GameObject destoryEffect;
    //坦克下方的名字标签，由服务器在生成坦克前写入名字
    public TMP_Text nameLabel;
    NetworkVariable<int> bulletCount = new(5);
    NetworkVariable<FixedString64Bytes> playerName = new();
    //炮塔本地角度，服务器写入，其他客户端用它复现炮塔朝向
    //初值 270 对应 prefab 里炮塔的 -90 度，避免开局或中途加入的客户端先把炮塔掰到 0 度
    NetworkVariable<float> turretAngle = new(270f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    //服务器端的身份标记：电脑玩家不是真实连接，用虚拟 id 计分
    [System.NonSerialized] public bool isBot;
    [System.NonSerialized] public ulong playerId;

    public int Ammo => bulletCount.Value;
    public string PlayerName => playerName.Value.ToString();

    /// <summary>子弹初速度，取自子弹 prefab；取不到子弹时返回 0。</summary>
    public float BulletSpeed
    {
        get
        {
            if (bulletTemplate == null && bullet != null) bulletTemplate = bullet.GetComponent<BulletController>();
            return bulletTemplate != null ? bulletTemplate.BulletSpeed : 0f;
        }
    }

    BulletController bulletTemplate;

    public override void OnNetworkSpawn()
    {
        playerId = OwnerClientId;
        turretAngle.OnValueChanged += OnTurretAngleChanged;
        playerName.OnValueChanged += OnPlayerNameChanged;
        ApplyPlayerName();
        if (IsServer)
        {
            //开局先把真实炮塔角度写进去；之后定期兜底，保证中途加入的客户端也能拿到正确朝向
            SyncTurretAngle();
            InvokeRepeating(nameof(SyncTurretAngle), 0.25f, 0.25f);
        }
        else if (!IsOwner)
        {
            ApplyTurretAngle(turretAngle.Value);
        }
    }

    public override void OnNetworkDespawn()
    {
        turretAngle.OnValueChanged -= OnTurretAngleChanged;
        playerName.OnValueChanged -= OnPlayerNameChanged;
        CancelInvoke(nameof(SyncTurretAngle));
    }

    public void SetPlayerId(ulong id)
    {
        playerId = id;
    }

    /// <summary>
    /// 服务器在生成坦克前写入玩家名字，随 NetworkObject 一起同步给所有客户端。
    /// 生成前 IsServer 还没赋值，所以这里不能靠 IsServer 判断；已生成后只允许服务器改。
    /// </summary>
    public void SetPlayerName(FixedString64Bytes name)
    {
        if (IsSpawned && !IsServer) return;
        playerName.Value = name;
        ApplyPlayerName();
    }

    void OnPlayerNameChanged(FixedString64Bytes previous, FixedString64Bytes current)
    {
        ApplyPlayerName();
    }

    void ApplyPlayerName()
    {
        if (nameLabel == null) return;
        nameLabel.text = playerName.Value.ToString();
        //加粗一点，地图缩小时名字也能看清
        var material = nameLabel.fontSharedMaterial;
        if (material != null) material.SetFloat(ShaderUtilities.ID_FaceDilate, 0.55f);
        nameLabel.ForceMeshUpdate();
        //动态字体第一次遇到新字时只写进了 CPU 侧的图集，这里补一次上传，否则新名字的字显示不出来
        var font = nameLabel.font;
        if (font != null && font.atlasPopulationMode == AtlasPopulationMode.Dynamic && font.atlasTextures != null)
        {
            foreach (var atlas in font.atlasTextures)
            {
                if (atlas != null) atlas.Apply(false, false);
            }
        }
    }

    void OnTurretAngleChanged(float previous, float current)
    {
        //本机自己转向，不走服务器回声；其他客户端按服务器角度复现
        if (IsOwner) return;
        ApplyTurretAngle(current);
    }

    void ApplyTurretAngle(float angle)
    {
        if (turret == null) return;
        turret.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
    }

    // Start is called before the first frame update
    void Start()
    {
        if (IsOwner && !isBot)
        {
            var coms = gameObject.GetComponentsInChildren<SpriteRenderer>();
            foreach (var com in coms)
            {
                com.color = new Color(0.9f, 0.9f, 1f);
            }
        }
        fixedNetworkTransform = GetComponent<FixedNetworkTransform>();
    }

    // Update is called once per frame
    void Update()
    {
        if (!IsLocalPlayer || isBot) return;
        if (InputBindings.WasPressedThisFrame(GameAction.Fire))
        {
            if (bulletCount.Value > 0)
                fire_ServerRpc();
        }
    }

    private void FixedUpdate()
    {
        if (!IsLocalPlayer || isBot) return;

        float throttle = 0f;
        if (InputBindings.IsHeld(GameAction.Forward)) throttle += 1f;
        else if (InputBindings.IsHeld(GameAction.Backward)) throttle -= 1f;

        float steer = 0f;
        if (InputBindings.IsHeld(GameAction.TurnLeft)) steer += 1f;
        else if (InputBindings.IsHeld(GameAction.TurnRight)) steer -= 1f;

        if (throttle != 0f || steer != 0f) ApplyDrive(throttle, steer);

        if (InputBindings.IsHeld(GameAction.TurretLeft))
        {
            ApplyTurret(1f);
            if (!IsServer) updateMovement_ServerRpc(1f);
        }
        else if (InputBindings.IsHeld(GameAction.TurretRight))
        {
            ApplyTurret(-1f);
            if (!IsServer) updateMovement_ServerRpc(-1f);
        }
    }

    FixedNetworkTransform fixedNetworkTransform;

    /// <summary>
    /// 本地/服务器通用的驾驶接口。throttle 为前后，steer 为左右，范围 -1..1。
    /// </summary>
    public void ApplyDrive(float throttle, float steer)
    {
        if (fixedNetworkTransform == null) fixedNetworkTransform = GetComponent<FixedNetworkTransform>();
        if (fixedNetworkTransform == null) return;
        if (throttle != 0f)
            fixedNetworkTransform.addMovement(Vector3.up * (throttle * Time.fixedDeltaTime * 5f));
        if (steer != 0f)
            fixedNetworkTransform.addRotate(Vector3.forward * (steer * 180f * Time.fixedDeltaTime));
    }

    public void ApplyTurret(float steer)
    {
        if (turret == null || steer == 0f) return;
        turret.transform.Rotate(Vector3.forward, steer * 180f * Time.fixedDeltaTime);
        SyncTurretAngle();
    }

    /// <summary>
    /// 以不超过 180 度/秒的速度把炮塔转向一个世界方向，电脑玩家用它做精确瞄准。
    /// </summary>
    public void AimTurretTowards(Vector3 worldDirection)
    {
        if (turret == null) return;
        worldDirection.z = 0f;
        if (worldDirection.sqrMagnitude < 0.0001f) return;
        float delta = Vector3.SignedAngle(turret.transform.up, worldDirection, Vector3.forward);
        float step = Mathf.Clamp(delta, -180f * Time.fixedDeltaTime, 180f * Time.fixedDeltaTime);
        if (Mathf.Abs(step) < 0.0001f) return;
        turret.transform.Rotate(Vector3.forward, step);
        SyncTurretAngle();
    }

    void SyncTurretAngle()
    {
        if (!IsServer || !IsSpawned || turret == null) return;
        turretAngle.Value = turret.transform.localEulerAngles.z;
    }

    void turretLeft() { ApplyTurret(1f); }
    void turretRight() { ApplyTurret(-1f); }
    [ServerRpc]
    void fire_ServerRpc()
    {
        TryFire();
    }

    /// <summary>
    /// 服务器端开火。真人通过 ServerRpc 调用，电脑玩家直接调用。
    /// </summary>
    public bool TryFire()
    {
        if (!IsServer || !IsSpawned) return false;
        if (bulletCount.Value <= 0) return false;

        RaycastHit2D[] hits = new RaycastHit2D[1];
        GetComponent<Collider2D>().Raycast(turret.transform.up, hits);
        var hit = hits[0];
        var obj = Instantiate(bullet, turret.transform.position + turret.transform.up * Mathf.Min(hit.distance, 1.2f), turret.transform.rotation);
        var bulletController = obj.GetComponent<BulletController>();
        //记录射手，命中时用于记击杀
        bulletController.shooterClientId = playerId;
        obj.GetComponent<NetworkObject>().Spawn(true);
        bulletCount.Value -= 1;
        Invoke(nameof(bulletCountAdd), bulletController.BulletLifeTime);
        return true;
    }

    void bulletCountAdd()
    {
        bulletCount.Value += 1;
    }

    //客户端只上报炮塔旋转方向；具体按键由本地设置决定，不能把 KeyCode 直接发给服务器
    [ServerRpc(Delivery = RpcDelivery.Unreliable)]
    void updateMovement_ServerRpc(float turretDirection) {
        if (turretDirection > 0f) turretLeft();
        else if (turretDirection < 0f) turretRight();
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if(collision.gameObject.tag=="Bullet")
        {
            if (IsServer)
            {
                var playerListManager = FindObjectOfType<PlayerListManager>();
                if (playerListManager != null)
                {
                    //击杀记给射手；自己打中自己不算击杀
                    var bulletController = collision.gameObject.GetComponent<BulletController>();
                    if (bulletController != null
                        && bulletController.shooterClientId != ulong.MaxValue
                        && bulletController.shooterClientId != playerId)
                    {
                        playerListManager.AddKill(bulletController.shooterClientId);
                    }
                    //不管是死在谁手里，被击中的坦克都记一次死亡
                    playerListManager.AddDeath(playerId);
                }

                if (GameObject.FindGameObjectsWithTag("Tank").Length <= 2)
                {
                    MapGenerator gen = FindObjectOfType<MapGenerator>();
                    gen.ResetAndGenerateLater(2.0f);
                }
                showDestroyEffect_ClientRpc();
                gameObject.GetComponent<NetworkObject>().Despawn(true);
            }
        }
    }

    [ClientRpc]
    void showDestroyEffect_ClientRpc()
    {
        Instantiate(destoryEffect, transform.position, Quaternion.identity);
    }
}
