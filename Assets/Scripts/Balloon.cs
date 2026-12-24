using TMPro;
using UnityEngine;

namespace AzurGames.Ballooons
{
    [RequireComponent(typeof(Collider2D))]
    public class Balloon : MonoBehaviour
    {
        public float Speed;
        public Colors Color;

        private int _remainHealth;
        
        public event System.Action<Balloon> OnDeath;

        public void SetMaxHealth(int health)
        {
            _remainHealth = health;
        }
        
        protected void Update()
        {
            transform.position += Speed * Vector3.up * Time.deltaTime;
        }

        private void OnMouseDown()
        {
            _remainHealth--;
            
            if(_remainHealth <= 0)
            {
                OnDeath?.Invoke(this);
            }
        }
    }
}
