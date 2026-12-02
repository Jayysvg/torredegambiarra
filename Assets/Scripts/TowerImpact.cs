using UnityEngine;

namespace TorreDeGambiarra
{
    internal sealed class TowerImpact : MonoBehaviour
    {
        public TowerGame Game { get; set; }
        public AudioClip Clip { get; set; }
        public bool Cushions { get; set; }
        private bool cushioned;

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (collision.contactCount == 0)
                return;
            ContactPoint2D contact = collision.GetContact(0);
            float speed = Mathf.Abs(Vector2.Dot(collision.relativeVelocity, contact.normal));
            Rigidbody2D incoming = collision.otherRigidbody;
            TowerImpact support = collision.rigidbody != null ? collision.rigidbody.GetComponent<TowerImpact>() : null;
            if (!cushioned && speed > 0.6f && Game.CanCushion(incoming) && support != null && support.Cushions
                && contact.normal.y >= 0.6f && contact.point.y < incoming.worldCenterOfMass.y)
            {
                Vector2 velocity = incoming.linearVelocity;
                incoming.linearVelocity = new Vector2(velocity.x * 0.52f, Mathf.Min(velocity.y, 0f) * 0.48f);
                incoming.angularVelocity *= 0.52f;
                cushioned = true;
                Game.PlayCushion(support.Clip, contact.point);
                return;
            }
            if (Clip != null)
                Game.PlayImpact(Clip, speed, contact.point);
        }
    }
}
