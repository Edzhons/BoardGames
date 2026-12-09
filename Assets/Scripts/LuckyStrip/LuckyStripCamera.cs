using UnityEngine;

/// <summary>
/// Lucky Strip camera: a tilted 2.5D view of the whole table. With "follow player" on it leans in towards the
/// player who is moving and returns to the full table when it's time to bet and roll.
/// </summary>
public sealed class LuckyStripCamera : MonoBehaviour
{
    static readonly Vector3 OverviewPosition = new Vector3(0, 17.8f, -15.4f);
    static readonly Vector3 OverviewLookAt = new Vector3(0, -.6f, -.9f);
    static readonly Vector3 FollowOffset = new Vector3(0, 10.5f, -9f);

    Camera cam;
    Transform target;
    Vector3 velocity, lookVelocity, currentLook;
    float smoothTime = .6f;
    bool forceOverview = true;

    public void Init(Camera camera)
    {
        cam = camera;
        cam.fieldOfView = 42f;
        cam.nearClipPlane = .2f; cam.farClipPlane = 400f;
        transform.position = OverviewPosition + new Vector3(0, 10, -12);
        currentLook = OverviewLookAt;
        transform.LookAt(currentLook);
    }

    /// <summary>Leans towards a moving player (only when the camera setting is "follow player").</summary>
    public void Follow(Transform t) { target = t; forceOverview = false; }
    public void ShowBoard() { target = null; forceOverview = true; }
    public void SetSnappy(bool snappy) => smoothTime = snappy ? .3f : .6f;

    void LateUpdate()
    {
        if (cam == null) return;
        Vector3 desiredPosition = OverviewPosition, desiredLook = OverviewLookAt;
        if (!forceOverview && target != null && GameSettings.CameraFollow)
        {
            Vector3 focus = target.position;
            float limit = LuckyStripLayout.BoardSize * .3f;
            focus.x = Mathf.Clamp(focus.x, -limit, limit);
            focus.z = Mathf.Clamp(focus.z, -limit, limit);
            focus.y = Mathf.Max(0, focus.y * .4f);
            desiredLook = focus + Vector3.up * .5f;
            desiredPosition = focus + FollowOffset;
        }
        transform.position = Vector3.SmoothDamp(transform.position, desiredPosition, ref velocity, smoothTime);
        currentLook = Vector3.SmoothDamp(currentLook, desiredLook, ref lookVelocity, smoothTime * .8f);
        transform.rotation = Quaternion.LookRotation(currentLook - transform.position);
    }
}
