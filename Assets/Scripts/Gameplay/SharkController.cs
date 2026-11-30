using UnityEngine;
using System.Collections;

// The shark behind the fish. Normally it stays back; after a mistake it rushes close (TriggerChase),
// then backs off after chaseDuration. On the Shark in the Game scene; GameManager tells it when to chase.
public class SharkController: MonoBehaviour
{

    [Header("Shark Starting/Idle Position to Follow Player")]
    [SerializeField] Transform FishPlayer;

    [Header("X Offsets Relative to Player")]
    [SerializeField] float startingPosition = -5f; // Normal distance behind fish
    [SerializeField] float dangerXOffset = -2.3f; //Close in on Fish

    [Header("How Long The Shark Chases From Behind")]
    [SerializeField] float chaseDuration = 4f;
    [SerializeField] float SharkAwaySpeed = 2.5f;
    [SerializeField] float SharkMoveCloseSpeed = 15f;
    [SerializeField] float followSpeedY = 10f;

    // GameManager reads this: a mistake while the shark is close ends the run
    public bool IsChasingClose{get; private set;}
    Animator animator;
    Coroutine retreatCoroutine;
    float targetXPosition;

    void Awake()
    {
        animator = GetComponent<Animator>();
    }

    void Start()
    {
        targetXPosition = startingPosition;
       if (FishPlayer != null)
       {
           transform.position = new Vector3(FishPlayer.position.x + targetXPosition, FishPlayer.position.y, 0f);
       }
    }

    // Follows the fish every frame, moving faster while chasing so the rush looks sudden
    void Update()
    {
        if (FishPlayer == null) return;

        float targetX = FishPlayer.position.x + targetXPosition;
        float targetY = FishPlayer.position.y;
        float currentMoveSpeed = IsChasingClose ? SharkMoveCloseSpeed : SharkAwaySpeed;

        float newX = Mathf.MoveTowards(transform.position.x, targetX, currentMoveSpeed * Time.deltaTime);
        float newY = Mathf.Lerp(transform.position.y, targetY, followSpeedY * Time.deltaTime);
        transform.position = new Vector3(newX, newY, 0f);
    }

    // Called by GameManager.HandleMistake. currStage (the mistake count) sets the shark's animation stage
    public void TriggerChase(int currStage)
    {
        IsChasingClose = true;
        targetXPosition = dangerXOffset;

        if (animator != null)
        {
            animator.SetInteger("SharkStage", currStage);
        }

        if (retreatCoroutine != null)
        {
            StopCoroutine(retreatCoroutine);
        }
        retreatCoroutine = StartCoroutine(SharkRetreatAfterChase());
    }

    // Waits chaseDuration seconds (game time, so it pauses on the game over screen), then backs off
    IEnumerator SharkRetreatAfterChase()
    {
        yield return new WaitForSeconds(chaseDuration);
        IsChasingClose = false;
       targetXPosition = startingPosition;

        if (animator != null)
        {
            animator.SetInteger("SharkStage", 0);
        }
    }

    // Sends the shark back right away. Called by GameManager when a skip word token or an extra life is used
    public void ResetShark()
    {
        if (retreatCoroutine != null)
        {
            StopCoroutine(retreatCoroutine);
        }

        IsChasingClose = false;
        targetXPosition = startingPosition;

        if (animator != null)
        {
            animator.SetInteger("SharkStage", 0);
        }
        
        if (FishPlayer != null)
        {
            transform.position = new Vector3(FishPlayer.position.x + targetXPosition, FishPlayer.position.y, 0f);
        }
    }
}
