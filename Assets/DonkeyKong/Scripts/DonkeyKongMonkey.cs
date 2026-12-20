using System.Collections.Generic;
using UnityEngine;

namespace DonkeyKong
{
    public class DonkeyKongMonkey : MonoBehaviour
    {
        [SerializeField] private DonkeyKongGame _game;
        [SerializeField] private DonkeyKongBarrel _barrelPrefab;
        [SerializeField] private Animator _animator;
        [SerializeField] private Transform _barrelSpawnPoint;
        [SerializeField] private Vector2 _offset;
        [SerializeField] private Vector2 _size;


        private readonly List<DonkeyKongBarrel> m_Barrels = new();
        private float m_ElapsedTime;
        private bool m_Throwing;


        private void Awake()
        {
            _animator.enabled = false;
            DonkeyKongBarrel.OnAnyDestroyed += OnBarrelDestroyed;
        }

        private void OnDestroy()
        {
            DonkeyKongBarrel.OnAnyDestroyed -= OnBarrelDestroyed;
        }

        private void OnDrawGizmos()
        {
            var center = GetCenter();
            var size = GetSize();
            Gizmos.color = Color.black;
            Gizmos.DrawWireCube(center, size);
        }

        public void Step()
        {
            var dt = _game.GetDeltaTime();
            var barrelThrowInterval = _game.GetConfig().barrelThrowInterval;
            m_ElapsedTime += dt;

            if (!m_Throwing && m_ElapsedTime + 0.67f > barrelThrowInterval)
            {
                m_Throwing = true;
                _animator.SetTrigger("throwBarrel");
            }

            _animator.Update(dt);

            for (var i = 0; i < m_Barrels.Count; )
            {
                var barrel = m_Barrels[i];
                barrel.Step();

                if (i < m_Barrels.Count && m_Barrels[i] == barrel)
                {
                    i++;
                }
            }
            
            if (m_ElapsedTime > barrelThrowInterval)
            {
                m_Throwing = false;
                m_ElapsedTime = 0f;
                ThrowBarrel();
            }
        }


        private void OnBarrelDestroyed(DonkeyKongBarrel barrel)
        {
            m_Barrels.Remove(barrel);
        }
        
        
        private void ThrowBarrel()
        {
            var position = _barrelSpawnPoint.position;
            var barrel = Instantiate(_barrelPrefab);
            barrel.SetGame(_game);
            barrel.SetPosition(position);
            m_Barrels.Add(barrel);
        }


        public Vector2 GetCenter()
        {
            return (Vector2) transform.position + _offset;
        }

        public Vector2 GetSize()
        {
            return _size;
        }
        
        public List<DonkeyKongBarrel> GetBarrels()
        {
            return m_Barrels;
        }

        public void ResetState()
        {
            foreach (var barrel in m_Barrels)
            {
                barrel.gameObject.SetActive(false);
                Destroy(barrel.gameObject);
            }
            m_Barrels.Clear();
            m_Throwing = false;
            m_ElapsedTime = 0f;
            _animator.ResetTrigger("throwBarrel");
            _animator.Rebind();
            _animator.Update(0f);
        }
    }
}