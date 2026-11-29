using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public sealed class PickUp : MonoBehaviour
{
    [SerializeField] private Transform parent;
    [SerializeField] private float smoothSpeed = 8f;
    [SerializeField] private Vector3 pickupLocalPosition;

    private const string DefaultParentName = "Player";

    private Vector3 initialWorldScale;
    private Quaternion initialRotation;
    private Collider col;
    private Rigidbody rb;
    private PlaceableObj po;
    private PlaceDown placeDown;

    public bool IsPickedUp { get; private set; }

    private void Awake()
    {
        initialWorldScale = transform.lossyScale;
        initialRotation = transform.rotation;

        col = GetComponent<Collider>();
        rb = GetComponent<Rigidbody>();
        po = GetComponent<PlaceableObj>();
        placeDown = GetComponent<PlaceDown>();

        if (parent == null)
        {
            GameObject parentObject = GameObject.Find(DefaultParentName);
            if (parentObject != null) parent = parentObject.transform;
        }
    }

    private void Update()
    {
        if (!IsPickedUp) return;

        transform.localPosition = Vector3.Lerp(transform.localPosition, pickupLocalPosition, smoothSpeed * Time.deltaTime);
        transform.rotation = initialRotation;
        ApplyHeldWorldScale();
    }

    public void PickUpObject()
    {
        if (IsPickedUp) return;
        IsPickedUp = true;

        if (placeDown != null) placeDown.RemoveFromPlace();

        if (col != null) col.enabled = false;
        if (rb != null) rb.isKinematic = true;

        transform.SetParent(parent, false);
        transform.rotation = initialRotation;
        transform.localPosition = pickupLocalPosition;
        ApplyHeldWorldScale();
    }

    public void Drop()
    {
        if (!IsPickedUp) return;
        IsPickedUp = false;

        Vector3 worldPosition = parent.TransformPoint(pickupLocalPosition);

        transform.SetParent(null, true);
        transform.position = worldPosition;
        transform.rotation = initialRotation;
        transform.localScale = initialWorldScale;

        if (rb != null)
        {
            rb.isKinematic = false;
            rb.position = worldPosition;
            rb.rotation = initialRotation;
        }

        if (col != null) col.enabled = true;
        Physics.SyncTransforms();
    }

    private void ApplyHeldWorldScale()
    {
        if (parent == null) return;

        Vector3 parentScale = parent.lossyScale;
        transform.localScale = new Vector3(
            initialWorldScale.x / parentScale.x,
            initialWorldScale.y / parentScale.y,
            initialWorldScale.z / parentScale.z);
    }

    public void SetPickupPosition(Vector3 position)
    {
        pickupLocalPosition = position;
    }
}
