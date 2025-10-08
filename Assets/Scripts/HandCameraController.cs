using UnityEngine;

public class HandCameraFollow3D : MonoBehaviour
{
    [Header("Références")]
    public HandVisualizer visualizer;

    [Header("Suivi main")]
    public bool followHand = true;
    public Vector3 offset = new Vector3(0, 0.2f, -0.5f);
    public float followSpeed = 5f;
    public float rotationSpeed = 5f;

    [Header("Vitesse libre")]
    public float moveSpeed = 5f;
    public float sprintMultiplier = 2f;
    public float lookSpeed = 2f;
    public bool invertY = false;

    private float yaw = 0f;
    private float pitch = 0f;

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        yaw = transform.eulerAngles.y;
        pitch = transform.eulerAngles.x;
    }

    void Update()
    {
        if(Input.GetMouseButton(1)) HandleMouseLook();
        HandleMovement();

        // bascule suivi libre / main
        if (Input.GetKeyDown(KeyCode.F))
            followHand = !followHand;
    }

    void LateUpdate()
    {
        HandleFollowAndLook();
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

        if (Input.GetKey(KeyCode.E)) transform.position += Vector3.up * speed * Time.deltaTime;
        if (Input.GetKey(KeyCode.Q)) transform.position += Vector3.down * speed * Time.deltaTime;
    }

    void HandleFollowAndLook()
    {
        if (!followHand || visualizer == null || visualizer.Points == null) return;

        // calcul du centre de la main
        Vector3 center = Vector3.zero;
        for (int i = 0; i < visualizer.Points.Length; i++)
            center += visualizer.Points[i].transform.position;
        center /= visualizer.Points.Length;

        Vector3 targetPos = center + offset;

        // déplacement smooth
        transform.position = Vector3.Lerp(transform.position, targetPos, followSpeed * Time.deltaTime);

        // rotation vers le centre de la main
        Vector3 direction = center - transform.position;
        if (direction.sqrMagnitude > 0.001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(direction, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
        }
    }
}
