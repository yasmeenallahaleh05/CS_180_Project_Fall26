using Unity.VisualScripting;
using UnityEngine;
using System.Collections;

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

    void Update()
    {
        if (FishPlayer == null) return;

        float targetX = FishPlayer.position.x + targetXPosition;
        float targetY = FishPlayer.position.y;
        float currentMoveSpeed = IsChasingClose ? SharkMoveCloseSpeed : SharkAwaySpeed;

        float newX = Mathf.MoveTowards(transform.position.x, targetX, currentMoveSpeed * Time.unscaledDeltaTime);
        float newY = Mathf.Lerp(transform.position.y, targetY, followSpeedY * Time.unscaledDeltaTime);
        transform.position = new Vector3(newX, newY, 0f);
    }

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
