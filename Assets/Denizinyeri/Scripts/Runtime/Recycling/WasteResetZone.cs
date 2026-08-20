using UnityEngine;

namespace Denizinyeri.Recycling
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider))]
    public sealed class WasteResetZone : MonoBehaviour
    {
        private void Reset()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            WasteItem item = other.attachedRigidbody != null
                ? other.attachedRigidbody.GetComponent<WasteItem>()
                : other.GetComponentInParent<WasteItem>();

            if (item != null && !item.IsResolved)
                item.ReturnToSpawn();
        }
    }
}
