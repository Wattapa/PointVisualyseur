using UnityEngine;

public class SimpleCameraController : MonoBehaviour
{
    [Header("Vitesse de déplacement")]
    public float moveSpeed = 5f;
    public float sprintMultiplier = 2f;

    [Header("Souris / rotation")]
    public float lookSpeed = 2f;
    public bool invertY = false;

    private float yaw = 0f;
    private float pitch = 0f;

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        if(Input.GetMouseButton(1)) HandleMouseLook();
        HandleMovement();
    }

    void HandleMouseLook()
    {
        float mouseX = Input.GetAxis("Mouse X") * lookSpeed;
        float mouseY = Input.GetAxis("Mouse Y") * lookSpeed;

        yaw += mouseX;
        pitch += invertY ? mouseY : -mouseY;

        pitch = Mathf.Clamp(pitch, -90f, 90f);

        transform.eulerAngles = new Vector3(pitch, yaw, 0f);
    }

    void HandleMovement()
    {
        Vector3 move = new Vector3(Input.GetAxis("Horizontal"), 0, Input.GetAxis("Vertical"));
        move = transform.TransformDirection(move);

        float speed = moveSpeed * (Input.GetKey(KeyCode.LeftShift) ? sprintMultiplier : 1f);
        transform.position += move * speed * Time.deltaTime;

        // Monter/descendre avec Q / E
        if (Input.GetKey(KeyCode.E))
            transform.position += Vector3.up * speed * Time.deltaTime;
        if (Input.GetKey(KeyCode.Q))
            transform.position += Vector3.down * speed * Time.deltaTime;
    }
}
