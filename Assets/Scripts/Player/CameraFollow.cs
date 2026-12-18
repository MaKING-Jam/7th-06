using UnityEngine;

namespace MakingJam.Player
{
    [RequireComponent(typeof(Camera))]
    public sealed class CameraFollow : MonoBehaviour
    {
        public Transform target;
        [SerializeField] float leftEdge = -18f;
        [SerializeField] float rightEdge = 18f;
        [SerializeField, Min(0)] float smoothTime = 0.12f;
        Camera view;
        float speed;

        void OnEnable()
        {
            view = GetComponent<Camera>();
            speed = 0f;
            Follow(true);
        }

        void LateUpdate() => Follow(false);

        void Follow(bool snap)
        {
            if (!target || !view.orthographic) return;
            float halfWidth = view.orthographicSize * view.aspect;
            float min = leftEdge + halfWidth;
            float max = rightEdge - halfWidth;
            Vector3 position = transform.position;
            if (min >= max)
            {
                position.x = (leftEdge + rightEdge) * 0.5f;
                speed = 0f;
            }
            else
            {
                float goal = Mathf.Clamp(target.position.x, min, max);
                position.x = snap || smoothTime <= 0 ? goal :
                    Mathf.SmoothDamp(position.x, goal, ref speed, smoothTime);
                position.x = Mathf.Clamp(position.x, min, max);
            }
            transform.position = position;
        }
    }
}
