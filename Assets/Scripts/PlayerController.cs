using TMPro;
using Unity.Netcode;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Users;

public class PlayerController : NetworkBehaviour
{
    public enum PlayerType {Player1, Player2}

    [Header("Controls")]
    private PlayerInput playerInput;
    public bool invertShootDirection;
    private InputAction moveAction;
    private InputAction jumpAction;
    private InputAction shootAction;
    private InputAction escapeAction;

    [Header("Atributes")]
    public PlayerType player;
    public float Speed;
    public float FloatSpeed;
    public float JumpForce;
    public float escapeAmount = 0f;
    private int timesBubbled = 0;
    public float shotDelay; 
    private float lastShotTime = 0f;
    private bool isStunned = false;
    private bool hasBeenRobbed = false;

    [Header("GameObjects")]
    public GameObject escapeBar;
    public GameObject escapeBarFill;
    public GameObject projectilePrefab;
    public GameObject bubbled;
    public Transform shootPoint;
    public TextMeshProUGUI[] bubbledCount;
    public Animator anim;
    private Rigidbody2D rig;
    public GameController gc;
    public CoinSpawner coinSpawner;


    // void Awake()
    // {
    //     playerInput = GetComponent<PlayerInput>();

    //     moveAction = playerInput.currentActionMap.FindAction("Move");
    //     jumpAction = playerInput.currentActionMap.FindAction("Jump");
    //     shootAction = playerInput.currentActionMap.FindAction("Shoot");
    //     escapeAction = playerInput.currentActionMap.FindAction("Escape");
    // }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    // void Start()
    // {
        
    // }

    public override void OnNetworkSpawn()
    {
        rig = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        playerInput = GetComponent<PlayerInput>();

        // EI MARCOS, É AQUI!
        bubbledCount = new TextMeshProUGUI[3];

        // Saporra aqui não tá funcionando. Acho que tudo que modifica a UI aqui dentro precisa sair daqui e ir pra outro script
        bubbledCount[0] = GameObject.Find("P1BubbledSummary")
            ?.GetComponent<TextMeshProUGUI>();

        bubbledCount[1] = GameObject.Find("P1TimesBubbled")
            ?.GetComponent<TextMeshProUGUI>();

        bubbledCount[2] = GameObject.Find("P1BubbledTie")
            ?.GetComponent<TextMeshProUGUI>();

        moveAction = playerInput.currentActionMap.FindAction("Move");
        jumpAction = playerInput.currentActionMap.FindAction("Jump");
        shootAction = playerInput.currentActionMap.FindAction("Shoot");
        escapeAction = playerInput.currentActionMap.FindAction("Escape");
    }

    private TextMeshProUGUI FindText(string objectName)
    {
        GameObject foundObject = GameObject.Find(objectName);

        if (foundObject == null)
        {
            Debug.LogError($"Could not find an active GameObject named '{objectName}'.");
            return null;
        }

        TextMeshProUGUI text = foundObject.GetComponent<TextMeshProUGUI>();

        if (text == null)
        {
            Debug.LogError(
                $"The GameObject '{objectName}' does not have a TextMeshProUGUI component."
            );
        }

        return text;
    }

    // Update is called once per frame
    void Update()
    {

        if (!IsOwner)
        {
            return;
        }

        UpdateText(bubbledCount, timesBubbled);

        if(!isStunned)
        {
            Move();
            Jump();
            Shoot();
        }

        else
        {
            FillBar();
        }

        UpdateEscapeBar();
    }

    public void Move(){
        float horizontal = moveAction.ReadValue<float>();

        rig.linearVelocity = new Vector2(horizontal * Speed, rig.linearVelocity.y);

        anim.SetBool("Walk", horizontal != 0);

        if(horizontal > 0)
        {
            if(player == PlayerType.Player1)
            {
                transform.eulerAngles = Vector3.zero;
            }

            else
            {
                transform.eulerAngles = new Vector3(0,180,0);
            }
        }
        else if(horizontal < 0)
        {
            if(player == PlayerType.Player1)
            {
                transform.eulerAngles = new Vector3(0,180,0);
            }

            else
            {
                transform.eulerAngles = Vector3.zero;
            }
        }
    }

    void Jump()
    {
        if(jumpAction.WasPressedThisFrame())
        {
            if(rig.linearVelocity.y > 0)
            {
                rig.linearVelocity = new Vector2(rig.linearVelocity.x, 0f);
            }
            
            rig.AddForce(Vector2.up * JumpForce, ForceMode2D.Impulse);
        }
    }

    void Shoot()
    {
        if(shootAction.WasPressedThisFrame() && Time.time - lastShotTime >= shotDelay)
        {
            lastShotTime = Time.time;

            GameObject projectile = Instantiate(projectilePrefab, shootPoint.position, Quaternion.identity);
            
            Rigidbody2D rb = projectile.GetComponent<Rigidbody2D>();


            float direction;


            if(invertShootDirection)
            {
                if(player == PlayerType.Player1)
                {
                    direction = transform.eulerAngles.y == 0 ? -1 : 1;
                }
                
                else
                {
                    direction = transform.eulerAngles.y == 0 ? 1 : -1;
                }
            }

            else
            {
                if(player == PlayerType.Player1)
                {
                    direction = transform.eulerAngles.y == 0 ? 1 : -1;
                }
                
                else
                {
                    direction = transform.eulerAngles.y == 0 ? -1 : 1;
                }
            }
            
            rb.linearVelocity = new Vector2(direction * 10, 0);

            Destroy(projectile,5);
        }
    
    }
    
    void UpdateEscapeBar(){
        escapeAmount = Mathf.Clamp(escapeAmount, 0, 10);

        escapeBarFill.transform.localScale = new Vector2(0.05f, escapeAmount/ 10f);

        if (escapeAmount >= 10)
        {
            FreePlayer();
            escapeAmount = 0;
        }
    }

    void FillBar()
    {
        if (escapeAction.WasPressedThisFrame())
        {
            escapeAmount += 1;
        }
        
        escapeAmount = Mathf.Clamp(escapeAmount, 0, 10);
    }

    void StunPlayer()
    {
        isStunned = true;
        hasBeenRobbed = false;

        escapeBar.SetActive(true);
        bubbled.SetActive(true);

        timesBubbled++;

        FloatUp();
    }

    void FreePlayer()
    {
        isStunned = false;
        hasBeenRobbed = false;

        escapeBar.SetActive(false);
        bubbled.SetActive(false);

        rig.gravityScale = 1f;
    }

    public void StealCoin(PlayerController thief)
    {
        if(!isStunned || hasBeenRobbed)
            return;
        
        hasBeenRobbed = true;

        if (gc.GetCoins(player) > 0)
        {
            gc.RemoveCoin(player);
            gc.AddCoin(thief.player);
        }

        FreePlayer();
    }

    void FloatUp()
    {
        //invert gravity for this dude
        rig.gravityScale = -FloatSpeed;
    }

    void UpdateText(TextMeshProUGUI[] texts, int value)
    {
        if (texts == null)
            return;

        foreach (TextMeshProUGUI text in texts)
        {
            if (text != null)
            {
                text.text = value.ToString();
            }
        }
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            PlayerController otherPlayer = collision.gameObject.GetComponent<PlayerController>();

            if (otherPlayer != null)
            {
                otherPlayer.StealCoin(this);
            }
        }

        if (collision.gameObject.CompareTag("Projectile"))
        {
            StunPlayer();
        }

        else if (collision.gameObject.CompareTag("Spikes"))
        {   
            if (isStunned)
            {
                FreePlayer();
                gc.RemoveCoin(player);
            }
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if(other.gameObject.CompareTag("Coin"))
        {
            Destroy(other.gameObject);
            gc.AddCoin(player);
            coinSpawner.CoinCollected();
        }
    }
}
