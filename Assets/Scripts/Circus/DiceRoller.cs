using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// A real physics dice thrown into a felt dice tray far below the board. A dedicated camera renders the tray
/// into a texture shown in the HUD. The result is read from whichever face points up once the dice settles.
/// </summary>
public sealed class DiceRoller : MonoBehaviour
{
    public const int Layer = 31;
    static readonly Vector3 TrayCenter = new Vector3(0, -300, 0);
    const float TrayRadius = 3.2f;

    // Face values for each local axis of the Dice_d6 mesh (matches the teacher's side detectors):
    // +Y→2, −Y→5, +Z→1, −Z→6, +X→4, −X→3
    static readonly Vector3[] FaceAxes = { Vector3.up, Vector3.down, Vector3.forward, Vector3.back, Vector3.right, Vector3.left };
    static readonly int[] FaceValues = { 2, 5, 1, 6, 4, 3 };

    Rigidbody dice;
    Camera trayCamera;
    public RenderTexture Texture { get; private set; }
    public bool Rolling { get; private set; }
    public int LastValue { get; private set; }

    public static DiceRoller Create()
    {
        var go = new GameObject("Dice Roller");
        var roller = go.AddComponent<DiceRoller>();
        roller.Build();
        return roller;
    }

    void Build()
    {
        var A = CircusAssets.Get;
        var tray = new GameObject("Dice tray").transform;
        tray.SetParent(transform, false);
        tray.position = TrayCenter;

        var felt = WorldKit.Primitive(PrimitiveType.Cylinder, tray, "Felt", new Vector3(0, -.1f, 0), new Vector3(TrayRadius * 2.3f, .1f, TrayRadius * 2.3f), WorldKit.Lit(new Color32(196, 46, 66, 255), null, 1, .1f));
        WorldKit.Primitive(PrimitiveType.Cylinder, tray, "Rim", new Vector3(0, -.18f, 0), new Vector3(TrayRadius * 2.6f, .14f, TrayRadius * 2.6f), WorldKit.Lit(new Color32(255, 204, 70, 255), null, 1, .6f));
        for (int i = 0; i < 12; i++)
        {
            float a = i * 30f * Mathf.Deg2Rad;
            WorldKit.Primitive(PrimitiveType.Sphere, tray, "Tray star", new Vector3(Mathf.Cos(a) * TrayRadius * 1.05f, .0f, Mathf.Sin(a) * TrayRadius * 1.05f), Vector3.one * .3f, WorldKit.Glow(new Color32(255, 236, 160, 255), 1.5f), false, false);
        }

        var bounce = new PhysicsMaterial("Dice bounce") { bounciness = .35f, dynamicFriction = .45f, staticFriction = .6f, bounceCombine = PhysicsMaterialCombine.Maximum };
        var floor = new GameObject("Tray floor", typeof(BoxCollider)); floor.transform.SetParent(tray, false);
        floor.transform.localPosition = new Vector3(0, -.5f, 0);
        var floorCollider = floor.GetComponent<BoxCollider>(); floorCollider.size = new Vector3(20, 1, 20); floorCollider.sharedMaterial = bounce;
        for (int i = 0; i < 10; i++)
        {
            float a = i * 36f;
            var wall = new GameObject("Tray wall", typeof(BoxCollider)); wall.transform.SetParent(tray, false);
            wall.transform.localRotation = Quaternion.Euler(0, a, 0);
            wall.transform.localPosition = wall.transform.localRotation * new Vector3(0, 3, TrayRadius + .5f);
            var c = wall.GetComponent<BoxCollider>(); c.size = new Vector3(TrayRadius * 1.4f, 8, 1); c.sharedMaterial = bounce;
        }
        var lid = new GameObject("Tray lid", typeof(BoxCollider)); lid.transform.SetParent(tray, false); lid.transform.localPosition = new Vector3(0, 7.5f, 0);
        lid.GetComponent<BoxCollider>().size = new Vector3(20, 1, 20);

        var diceObject = A.dicePrefab != null ? Instantiate(A.dicePrefab, tray) : GameObject.CreatePrimitive(PrimitiveType.Cube);
        diceObject.name = "Physics dice";
        diceObject.transform.SetParent(tray, false);
        diceObject.transform.localPosition = new Vector3(0, .7f, 0);
        var dieRenderer = diceObject.GetComponentInChildren<Renderer>();
        if (dieRenderer != null && A.diceMaterial != null) dieRenderer.sharedMaterial = A.diceMaterial;
        var dieCollider = diceObject.GetComponent<Collider>(); if (dieCollider == null) dieCollider = diceObject.AddComponent<BoxCollider>();
        dieCollider.sharedMaterial = bounce;
        dice = diceObject.GetComponent<Rigidbody>(); if (dice == null) dice = diceObject.AddComponent<Rigidbody>();
        dice.mass = 1f; dice.linearDamping = .1f; dice.angularDamping = .25f; dice.interpolation = RigidbodyInterpolation.Interpolate;
        dice.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        dice.isKinematic = true;
        diceObject.AddComponent<DiceSounds>();
        ShowFace(UnityEngine.Random.Range(1, 7));

        WorldKit.SetLayer(tray.gameObject, Layer);

        Texture = new RenderTexture(512, 512, 24, RenderTextureFormat.ARGB32) { name = "Dice tray view", antiAliasing = 4 };
        Texture.Create();
        trayCamera = new GameObject("Dice tray camera").AddComponent<Camera>();
        trayCamera.transform.SetParent(transform, false);
        trayCamera.transform.position = TrayCenter + new Vector3(0, 7.2f, -5.6f);
        trayCamera.transform.LookAt(TrayCenter + new Vector3(0, .3f, 0));
        trayCamera.fieldOfView = 44f;
        trayCamera.cullingMask = 1 << Layer;
        trayCamera.clearFlags = CameraClearFlags.SolidColor;
        trayCamera.backgroundColor = new Color(0, 0, 0, 0);
        trayCamera.targetTexture = Texture;
        trayCamera.nearClipPlane = .1f; trayCamera.farClipPlane = 40f;
    }

    /// <summary>Throws the dice and reports the settled face value.</summary>
    public IEnumerator Roll(Action<int> onResult, int forcedValue = 0)
    {
        Rolling = true;
        GameAudio.Play(CircusAssets.Get.diceShake, .8f);
        int attempts = 0;
        int value;
        while (true)
        {
            Throw(attempts > 0);
            float settled = 0, elapsed = 0;
            yield return new WaitForFixedUpdate();
            while (elapsed < 4.5f)
            {
                elapsed += Time.deltaTime;
                bool still = dice.linearVelocity.sqrMagnitude < .0025f && dice.angularVelocity.sqrMagnitude < .0025f;
                settled = still ? settled + Time.deltaTime : 0f;
                if (settled > .25f && elapsed > .6f) break;
                yield return null;
            }
            value = ReadTop(out float alignment);
            attempts++;
            if (alignment > .92f || attempts >= 3) break; // re-throw a dice resting cocked against the wall
        }

        if (forcedValue >= 1 && forcedValue <= 6 && forcedValue != value)
        {
            // QA runs can force a value: settle the dice onto that face so picture and number always agree.
            yield return TurnTo(forcedValue);
            value = forcedValue;
        }
        else if (ReadTop(out float finalAlignment) == value && finalAlignment < .985f)
        {
            yield return TurnTo(value); // tidy up a slightly tilted landing
        }

        dice.isKinematic = true;
        LastValue = value;
        Rolling = false;
        onResult?.Invoke(value);
    }

    void Throw(bool gentle)
    {
        dice.isKinematic = false;
        dice.transform.position = TrayCenter + new Vector3(UnityEngine.Random.Range(-1.6f, 1.6f), 3.2f, -TrayRadius * .6f);
        dice.transform.rotation = UnityEngine.Random.rotation;
        dice.linearVelocity = new Vector3(UnityEngine.Random.Range(-3f, 3f), gentle ? 1f : UnityEngine.Random.Range(1f, 4f), UnityEngine.Random.Range(4f, 7f));
        dice.angularVelocity = UnityEngine.Random.onUnitSphere * UnityEngine.Random.Range(14f, 24f);
    }

    int ReadTop(out float alignment)
    {
        alignment = -1; int best = 1;
        for (int i = 0; i < FaceAxes.Length; i++)
        {
            float d = Vector3.Dot(dice.transform.TransformDirection(FaceAxes[i]), Vector3.up);
            if (d > alignment) { alignment = d; best = FaceValues[i]; }
        }
        return best;
    }

    /// <summary>Rotation (keeping the current yaw roughly) that puts the given face on top.</summary>
    Quaternion RotationFor(int value)
    {
        int index = Array.IndexOf(FaceValues, value);
        Vector3 axis = FaceAxes[Mathf.Max(0, index)];
        Quaternion faceUp = Quaternion.FromToRotation(axis, Vector3.up);
        return Quaternion.Euler(0, Mathf.Round(dice.transform.eulerAngles.y / 90f) * 90f + 20f, 0) * faceUp;
    }

    IEnumerator TurnTo(int value)
    {
        dice.isKinematic = true;
        Quaternion from = dice.transform.rotation, to = RotationFor(value);
        Vector3 start = dice.transform.position, end = new Vector3(start.x, TrayCenter.y + .7f, start.z);
        float t = 0;
        while (t < 1f)
        {
            t += Time.deltaTime / .25f;
            float k = Mathf.SmoothStep(0, 1, t);
            dice.transform.SetPositionAndRotation(Vector3.Lerp(start, end, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * .5f, Quaternion.Slerp(from, to, k));
            yield return null;
        }
    }

    /// <summary>Places the dice showing a given face (used before the first throw and in QA).</summary>
    public void ShowFace(int value)
    {
        dice.isKinematic = true;
        dice.transform.position = TrayCenter + new Vector3(0, .7f, 0);
        dice.transform.rotation = RotationFor(value);
    }

    void OnDestroy()
    {
        if (Texture != null) { Texture.Release(); Destroy(Texture); }
    }
}

/// <summary>Clack sound whenever the dice hits the tray.</summary>
public sealed class DiceSounds : MonoBehaviour
{
    float lastTime;
    void OnCollisionEnter(Collision collision)
    {
        if (Time.time - lastTime < .07f || collision.relativeVelocity.magnitude < 1.2f) return;
        lastTime = Time.time;
        GameAudio.Play(CircusAssets.Get.diceHit, Mathf.Clamp01(collision.relativeVelocity.magnitude / 8f), .15f);
    }
}
