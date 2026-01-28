using UnityEngine;
using System.Collections.Generic;

namespace Game
{
    /// <summary>
    /// 몬스터 개체수 전역 관리
    /// </summary>
    public static class MonsterPopulationManager
    {
        private static int _count = 0;
        private static List<Monster> _allMonsters = new List<Monster>();

        public static int Count => _count;
        public static List<Monster> AllMonsters => _allMonsters;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetCount()
        {
            _count = 0;
            _allMonsters.Clear();
        }

        public static void Register(Monster monster)
        {
            _count++;
            if (!_allMonsters.Contains(monster))
                _allMonsters.Add(monster);
        }

        public static void Unregister(Monster monster)
        {
            _count = Mathf.Max(0, _count - 1);
            _allMonsters.Remove(monster);
        }

        public static bool CanSpawn(int maxPopulation) => _count < maxPopulation;
    }

    [RequireComponent(typeof(Rigidbody))]
    public class Monster : MonoBehaviour
    {
        protected const string PLAYER_TAG = "Player";

        [Header("Movement")]
        [SerializeField] protected float _moveSpeed = 3.0f;

        [Header("Donut Spread")]
        [SerializeField] protected float _separationForce = 2.5f;   // 몬스터간 밀어내는 힘
        [SerializeField] protected float _separationRadius = 3.0f;  // 분리 힘 적용 거리
        [Range(0.3f, 1.0f)]
        [SerializeField] protected float _chaseWeight = 0.6f;
        [SerializeField] protected float _minDistanceToPlayer = 2.0f; // 플레이어와 최소 거리

        [Header("Spawn")]
        [SerializeField] protected float _spawnInterval = 2.0f;
        [SerializeField] protected int _maxPopulation = 30;
        [SerializeField] protected float _spawnRadius = 2.0f;

        protected float _spawnTimer;
        protected Transform _target;
        protected SpriteRenderer _spriteRenderer;
        protected Rigidbody _rigidbody;
        protected bool _hasTarget;

        protected virtual void Awake()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
            _rigidbody = GetComponent<Rigidbody>();
            InitializeSpawnTimer();
            MonsterPopulationManager.Register(this);
        }

        protected virtual void Start() => FindTarget();

        protected virtual void FixedUpdate()
        {
            if (!_hasTarget || _target == null)
            {
                _rigidbody.velocity = Vector3.zero;
                return;
            }
            MoveWithDonutSpread();
        }

        protected virtual void Update()
        {
            if (_target != null) UpdateSpriteFlip();
            UpdateSpawnTimer();
        }

        protected virtual void OnDestroy() => MonsterPopulationManager.Unregister(this);
        protected virtual void OnBecameInvisible() => SetSpriteVisibility(false);
        protected virtual void OnBecameVisible() => SetSpriteVisibility(true);

        private void InitializeSpawnTimer() => _spawnTimer = _spawnInterval;

        protected virtual void FindTarget()
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag(PLAYER_TAG);
            if (playerObj != null)
            {
                _target = playerObj.transform;
                _hasTarget = true;
            }
        }

        /// <summary>
        /// 도넛 형태로 퍼지며 플레이어 추적
        /// </summary>
        protected virtual void MoveWithDonutSpread()
        {
            Vector3 toPlayer = _target.position - transform.position;
            float distanceToPlayer = toPlayer.magnitude;
            Vector3 chaseDirection = Vector3.zero;

            // 플레이어와 최소 거리 유지 (도넛 구멍)
            if (distanceToPlayer < _minDistanceToPlayer)
            {
                // 너무 가까우면 강하게 밀려남
                chaseDirection = -toPlayer.normalized;
            }
            else if (distanceToPlayer < _minDistanceToPlayer + 1.5f)
            {
                // 도넛 영역 내에서는 접선 방향으로 이동 (원형 유지)
                Vector3 tangent = Vector3.Cross(Vector3.up, toPlayer.normalized);
                chaseDirection = tangent * 0.3f;
            }
            else
            {
                // 멀리 있으면 플레이어에게 접근
                chaseDirection = toPlayer.normalized;
            }

            // 분리 힘 계산 (크기 유지)
            Vector3 separationForce = CalculateSeparationForce();
            
            // chaseWeight를 적용하여 추적과 분리 힘 균형 조절
            Vector3 finalDirection = (chaseDirection * _chaseWeight) + (separationForce * (1f - _chaseWeight));

            if (finalDirection.magnitude > 0.01f)
                finalDirection.Normalize();

            Vector3 targetVelocity = new Vector3(finalDirection.x, 0f, finalDirection.z) * _moveSpeed;
            _rigidbody.velocity = targetVelocity;
        }

        /// <summary>
        /// 주변 몬스터로부터 밀려나는 힘 계산 (Boid Separation)
        /// </summary>
        protected virtual Vector3 CalculateSeparationForce()
        {
            Vector3 separationForce = Vector3.zero;
            int neighborCount = 0;

            foreach (Monster other in MonsterPopulationManager.AllMonsters)
            {
                if (other == this || other == null) continue;

                Vector3 toOther = other.transform.position - transform.position;
                float distance = toOther.magnitude;

                if (distance < _separationRadius && distance > 0.01f)
                {
                    // 거리가 가까울수록 강하게 밀어냄
                    Vector3 awayFromOther = -toOther.normalized;
                    float strength = 1f - (distance / _separationRadius);
                    separationForce += awayFromOther * strength;
                    neighborCount++;
                }
            }

            if (neighborCount > 0)
                separationForce /= neighborCount;

            // 크기 정보 유지하며 _separationForce 적용
            return separationForce * _separationForce;
        }

        protected virtual void UpdateSpriteFlip()
        {
            if (_spriteRenderer == null) return;
            _spriteRenderer.flipX = _target.position.x < transform.position.x;
        }

        private void SetSpriteVisibility(bool visible)
        {
            if (_spriteRenderer != null) _spriteRenderer.enabled = visible;
        }

        protected virtual void UpdateSpawnTimer()
        {
            if (!CanSpawn()) return;

            _spawnTimer -= Time.deltaTime;
            if (_spawnTimer <= 0f)
            {
                SpawnClone();
                _spawnTimer = _spawnInterval;
            }
        }

        protected virtual bool CanSpawn()
        {
            return _spawnInterval > 0f && MonsterPopulationManager.CanSpawn(_maxPopulation);
        }

        protected virtual void SpawnClone()
        {
            if (!MonsterPopulationManager.CanSpawn(_maxPopulation)) return;

            Vector3 spawnPos = CalculateSpawnPosition();
            GameObject clone = Instantiate(gameObject, spawnPos, transform.rotation);

            int cloneIndex = clone.name.IndexOf("(");
            if (cloneIndex > 0)
                clone.name = clone.name.Substring(0, cloneIndex);
        }

        /// <summary>
        /// 플레이어 반대 방향에서 스폰
        /// </summary>
        protected virtual Vector3 CalculateSpawnPosition()
        {
            Vector3 awayFromPlayer = (transform.position - _target.position).normalized;
            Vector2 randomOffset = Random.insideUnitCircle * _spawnRadius;
            Vector3 offset = new Vector3(randomOffset.x, 0f, randomOffset.y);
            return transform.position + awayFromPlayer * (_spawnRadius * 0.5f) + offset;
        }
    }
}
