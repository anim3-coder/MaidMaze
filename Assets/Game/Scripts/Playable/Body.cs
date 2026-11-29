using Mirror;
using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Mathematics;

/// <summary>
/// Тело, То чем управляет Player.
/// </summary>
public class Body : NetworkBehaviour
{
    [SerializeField] private Rigidbody2D rig;
    [SerializeField] private float speed;
    [SerializeField] private SpriteRenderer renderer;
    [SerializeField] private Animator animator;
    [SerializeField] private UI_PlayerName m_playerName;
    [SyncVar] public uint playerNetId;

    private InputAction move;
    private InputAction jump;
    private InputActionAsset asset => InputSystem.actions;

    [Header("Jump")]
    [SerializeField] private float jumpForce = 6f;
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCheckRadius = 0.15f;
    [SerializeField] private LayerMask groundLayer;
    [Header("Air Control")]
    [Tooltip("Скорость изменения X-скорости в воздухе, юниты/сек²")]
    [SerializeField] private float airAcceleration = 15f;
    private bool isGrounded;

    public void SetPlayerName(string v) => m_playerName.SetName(v);

    #region linearVelocity
    [SerializeField] private float smoothing = 0.15f;
    private Vector2 lastPosition;
    private Vector2 estimatedVelocity;
    public Vector2 linearVelocity
    {
        get
        {
            if (isOwned) return rig.linearVelocity;
            return estimatedVelocity;
        }
    }
    private void UpdateLV()
    {
        Vector2 current = transform.position;
        Vector2 delta = current - lastPosition;
        Vector2 instantVelocity = delta / Time.deltaTime;
        estimatedVelocity = Vector2.Lerp(instantVelocity, estimatedVelocity, smoothing);
        lastPosition = current;
    }
    #endregion

    public override void OnStartAuthority()
    {
        rig.bodyType = RigidbodyType2D.Dynamic;
        move = asset.FindAction("Move");
        jump = asset.FindAction("Jump");
    }

    public Player GetPlayer()
    {
        if (NetworkClient.spawned.TryGetValue(playerNetId, out NetworkIdentity identity))
            return identity.GetComponent<Player>();
        return null;
    }

    public override void OnStartClient()
    {
        SetPlayerName(GetPlayer().Name);
    }

    private void Update()
    {
        if (isOwned)
            UpdateOwned();
        else
            UpdateOther();

        if (math.abs(linearVelocity.x) > 0 && isGrounded)
        {
            animator.SetBool("IsWalk", true);
            renderer.flipX = linearVelocity.x > 0 ? false : true;
        }
        else
        {
            animator.SetBool("IsWalk", false);
        }
    }

    private bool CheckGrounded()
    {
        if (groundCheck != null)
            return Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);

        return rig.IsTouchingLayers(groundLayer);
    }

    private void UpdateOwned()
    {
        isGrounded = CheckGrounded();
        float inputX = move.ReadValue<Vector2>().x;
        float targetX = inputX * speed;

        if (isGrounded)
        {
            rig.linearVelocity = new Vector2(targetX, rig.linearVelocity.y);
        }
        else
        {
            float newX = Mathf.MoveTowards(
                rig.linearVelocity.x,
                targetX,
                airAcceleration * Time.deltaTime);

            rig.linearVelocity = new Vector2(newX, rig.linearVelocity.y);
        }

        if (isGrounded && jump.WasPressedThisFrame())
            rig.linearVelocity = new Vector2(rig.linearVelocity.x, jumpForce);
    }

    private void UpdateOther()
    {
        isGrounded = CheckGrounded();
        UpdateLV();
    }
}