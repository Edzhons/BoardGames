using UnityEngine;

/// <summary>Race camera: follows the active racer (or shows the whole board), with smooth motion and an intro sweep.</summary>
public sealed class CameraRig : MonoBehaviour
{
    static readonly Vector3 FollowOffset = new Vector3(0, 7.2f, -9.6f);
    static readonly Vector3 OverviewPosition = new Vector3(2.2f, 26.5f, -26.5f);
    static readonly Vector3 OverviewLookAt = new Vector3(2.2f, -1.2f, -.4f);

    Camera cam;
    Transform target;
    Vector3 velocity, lookVelocity, currentLook;
    float smoothTime = .55f;
    bool forceOverview;
    float boardMinX = -15f, boardMaxX = 15f, boardMinZ = -6f, boardMaxZ = 6f;

    public bool Overview => forceOverview || !GameSettings.CameraFollow;

    public void Init(Camera camera, Bounds board)
    {
        cam = camera;
        boardMinX = board.min.x + 3f; boardMaxX = board.max.x - 3f;
        boardMinZ = board.min.z; boardMaxZ = board.max.z;
        cam.fieldOfView = 42f;
        cam.nearClipPlane = .2f; cam.farClipPlane = 400f;
        transform.position = OverviewPosition + new Vector3(0, 10, -12);
        currentLook = OverviewLookAt;
        transform.LookAt(currentLook);
    }

    public void Follow(Transform t) => target = t;
    public void ShowOverview(bool on) => forceOverview = on;

    /// <summary>Snap-free but quicker tracking for fast moves (cannon flights).</summary>
    public void SetSnappy(bool snappy) => smoothTime = snappy ? .25f : .55f;

    void LateUpdate()
    {
        if (cam == null) return;
        Vector3 desiredPosition, desiredLook;
        if (Overview || target == null)
        {
            desiredPosition = OverviewPosition;
            desiredLook = OverviewLookAt;
        }
        else
        {
            Vector3 focus = target.position;
            focus.x = Mathf.Clamp(focus.x, boardMinX, boardMaxX);
            focus.z = Mathf.Clamp(focus.z, boardMinZ, boardMaxZ);
            focus.y = Mathf.Max(0, focus.y * .5f);
            desiredLook = focus + Vector3.up * .8f;
            desiredPosition = focus + FollowOffset;
        }
        transform.position = Vector3.SmoothDamp(transform.position, desiredPosition, ref velocity, smoothTime);
        currentLook = Vector3.SmoothDamp(currentLook, desiredLook, ref lookVelocity, smoothTime * .8f);
        transform.rotation = Quaternion.LookRotation(currentLook - transform.position);
    }
}
