using UnityEngine;

namespace StarSproutRally
{
    public sealed class FollowCamera : MonoBehaviour
    {
        public Transform Target;
        Vector3 velocity;
        void LateUpdate()
        {
            if (!Target) return;
            Vector3 desired = Target.position - Target.forward * 8.5f + Vector3.up * 5f;
            transform.position = Vector3.SmoothDamp(transform.position, desired, ref velocity, .16f);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(Target.position + Vector3.up - transform.position), 8f * Time.deltaTime);
        }
    }
}
