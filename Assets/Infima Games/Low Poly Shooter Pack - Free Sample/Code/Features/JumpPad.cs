using InfimaGames.LowPolyShooterPack;
using UnityEngine;

namespace CryingSnow.CheckoutFrenzy
{
    [RequireComponent(typeof(Collider))]
    public class JumpPad : MonoBehaviour
    {
        public float jumpForceMultiplier = 0.8f;
        private void OnTriggerEnter(Collider other)
        {
            var movement = other.GetComponent<InfimaGames.LowPolyShooterPack.Movement>();
            if (movement != null)
            {
                // Launch in forward + up direction
                Vector3 launchDir = transform.forward + transform.up * jumpForceMultiplier;
                
                movement.DirectionalJump(launchDir);
            }
        }

    }
}
