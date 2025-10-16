using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class BallThrower : MonoBehaviour
{
    [Header("Object References")]
    public GameObject ballPrefab;
    public Transform throwPoint;
    public GameObject visualBall;

    [Header("Throwing Parameters")]
    [Tooltip("Lực đẩy cơ bản về phía trước")]
    public float forwardForce = 8.0f;
    [Tooltip("Lực đẩy cơ bản lên trên để tạo vòng cung")]
    public float upwardForce = 6.0f;
    [Tooltip("Độ nhạy của tốc độ vuốt, con số càng nhỏ lực càng mạnh")]
    public float swipeVelocityScale = 0.001f;

    private InputAction touchPressAction;
    private InputAction touchPositionAction;
    
    private Vector2 swipeStartPos;
    private float swipeStartTime;
    
    private bool isBallReady = true;

    void Awake()
    {
        touchPressAction = new InputAction(type: InputActionType.Button, binding: "<Touchscreen>/primaryTouch/press");
        touchPositionAction = new InputAction(type: InputActionType.Value, binding: "<Touchscreen>/primaryTouch/position");

        touchPressAction.started += OnTouchStart;
        touchPressAction.canceled += OnTouchEnd;
    }

    void OnEnable()
    {
        touchPressAction.Enable();
        touchPositionAction.Enable();
    }

    void OnDisable()
    {
        touchPressAction.Disable();
        touchPositionAction.Disable();
    }

    private void OnTouchStart(InputAction.CallbackContext context)
    {
        if (!isBallReady) return;
        swipeStartPos = touchPositionAction.ReadValue<Vector2>();
        swipeStartTime = Time.time;
    }

    private void OnTouchEnd(InputAction.CallbackContext context)
    {
        if (!isBallReady) return;
        Vector2 swipeEndPos = touchPositionAction.ReadValue<Vector2>();
        float swipeEndTime = Time.time;
        ThrowBall(swipeEndPos, swipeEndTime);
    }
    
    private void ThrowBall(Vector2 swipeEndPos, float swipeEndTime)
    {
        isBallReady = false;
        visualBall.SetActive(false);

        GameObject ball = Instantiate(ballPrefab, throwPoint.position, throwPoint.rotation);
        Rigidbody rb = ball.GetComponent<Rigidbody>();
        if (rb == null) {
            Debug.LogError("Ball prefab is missing a Rigidbody component!");
            return;
        }
        
        float swipeDuration = swipeEndTime - swipeStartTime;
        if (swipeDuration <= 0.01f) swipeDuration = 0.1f;

        Vector2 swipeVector = swipeEndPos - swipeStartPos;
        float swipeVelocity = swipeVector.magnitude / swipeDuration;

        Vector3 baseForce = (Camera.main.transform.forward * forwardForce) + (Vector3.up * upwardForce);
        Vector3 finalForce = baseForce * swipeVelocity * swipeVelocityScale;
        
        rb.AddForce(finalForce, ForceMode.Impulse);

        StartCoroutine(ResetBallAfterDelay(1.5f));
    }

    private IEnumerator ResetBallAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        visualBall.SetActive(true);
        isBallReady = true;
    }
}
