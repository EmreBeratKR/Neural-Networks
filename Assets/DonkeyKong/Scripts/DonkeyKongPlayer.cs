using System;
using System.Collections.Generic;
using GeneticAlgorithm;
using Physics;
using UnityEngine;

namespace DonkeyKong
{
    public enum PlayerState
    {
        Idle,
        Walk,
        Jump,
        ClimbLadder,
        Win,
        Dead
    }
    
    public class DonkeyKongPlayer : MonoBehaviour,
        IGeneticAlgorithmEntity
    {
        [SerializeField] private Animator _animator;
        [SerializeField] private Vector2 _offset;
        [SerializeField] private float _radius;

        
        public static event Action<DonkeyKongPlayer> OnAnyStop;
        

        private IDonkeyKongPlayerInput m_Input;
        private IGeneticAlgorithmBrain m_Brain;
        private DonkeyKongGame m_Game;
        private PlayerState m_State;
        private float m_LastGroundedY;
        private float m_VerticalVelocity;
        private bool m_IsGrounded;
        private int m_FrameIndex = -1;
        private bool m_IsStop;

        private DonkeyKongLadder m_ClimbingLadder;
        private float m_MaxPathProgress;
        private int m_WinFrameIndex;
        private List<DonkeyKongBarrel> m_EscapedBarrels = new();
        

        private void OnDrawGizmos()
        {
            var center = GetCenter();
            var radius = GetRadius();
            Gizmos.color = Color.black;
            Gizmos.DrawWireSphere(center, radius);
        }

        public void Step()
        {
            if (!m_Game.IsStarted()) return;

            if (transform.position.y < -10f)
            {
                Die();
                return;
            }
            
            _animator.SetInteger("state", (int) m_State);
            
            if (!IsPlaying() || m_IsStop) return;

            m_FrameIndex += 1;
            
            if (m_State is PlayerState.Jump && m_IsGrounded && m_VerticalVelocity <= 0f)
            {
                m_State = PlayerState.Idle;
            }
            
            DieIfCollidesWithBarrel();
            DieIfCollidesWithMonkey();
            WinIfCollidesWithPrincess();
            
            if (!IsPlaying()) return;
            
            CheckBarrelJumpEscape();
            UseLadder();
            
            if (m_State is PlayerState.ClimbLadder)
            {
                UpdateMaxPathProgress();
                return;
            }
            
            HorizontalMovement();
            ApplyGravity();
            
            CollideWithGround();
            
            Jump();
            
            transform.position += Vector3.up * (m_VerticalVelocity * m_Game.GetDeltaTime());
            UpdateMaxPathProgress();
        }


        private void UpdateFacingDirection(bool isRight)
        {
            var scale = _animator.transform.localScale;
            var scaleX = Mathf.Abs(scale.x);
            scale.x = scaleX * (isRight ? 1f : -1f);
            _animator.transform.localScale = scale;
        }
        
        private void Jump()
        {
            if (m_Input.IsJump() && m_IsGrounded)
            {
                var gravity = Mathf.Abs(GetGravity());
                var maxHeight = m_Game.GetConfig().playerJumpHeight;
                var jumpSpeed = Mathf.Sqrt(2 * maxHeight * gravity);
                m_VerticalVelocity = jumpSpeed;
                m_State = PlayerState.Jump;
            }
        }
        
        private void HorizontalMovement()
        {
            var speed = m_Game.GetConfig().playerHorizontalSpeed;

            if (m_State is PlayerState.Walk)
            {
                m_State = PlayerState.Idle;
            }
            
            if (m_Input.IsGoRight())
            {
                var position = transform.position;
                var x = position.x + m_Game.GetDeltaTime() * speed;
                position.x = Mathf.Min(x, 4.14f);
                transform.position = position;
                UpdateFacingDirection(true);

                if (m_State is not PlayerState.Jump)
                {
                    m_State = PlayerState.Walk;
                }
            }
            
            else if (m_Input.IsGoLeft())
            {
                var position = transform.position;
                var x = position.x - m_Game.GetDeltaTime() * speed;
                position.x = Mathf.Max(x, -4.14f);
                transform.position = position;
                UpdateFacingDirection(false);
                
                if (m_State is not PlayerState.Jump)
                {
                    m_State = PlayerState.Walk;
                }
            }
        }

        private float GetGravity()
        {
            return -9.81f * m_Game.GetConfig().playerGravity;
        }
        
        private void ApplyGravity()
        {
            var gravity = GetGravity();
            m_VerticalVelocity += gravity * m_Game.GetDeltaTime();
        }
        
        private void DieIfCollidesWithBarrel()
        {
            var barrels = m_Game.GetMonkey().GetBarrels();

            try
            {
                foreach (var barrel in barrels)
                {
                    var center = GetCenter();
                    var radius = GetRadius();
                    var barrelCenter = barrel.GetCenter();
                    var barrelRadius = barrel.GetRadius();

                    if (Collisions2D.CircleAndCircleIntersection(center, radius, barrelCenter, barrelRadius))
                    {
                        m_EscapedBarrels.Remove(barrel);
                        
                        Die();
                    }
                }
            }
            catch (Exception) { /* ignored */ }
        }
        
        private void CheckBarrelJumpEscape()
        {
            if (m_State is not PlayerState.Jump) return;

            var barrels = m_Game.GetMonkey().GetBarrels();

            try
            {
                foreach (var barrel in barrels)
                {
                    if (m_EscapedBarrels.Contains(barrel)) continue;
                    
                    var center = GetCenter();
                    var radius = GetRadius();
                    var barrelCenter = barrel.GetEscapeCenter();
                    var barrelRadius = barrel.GetEscapeRadius();

                    if (Collisions2D.CircleAndCircleIntersection(center, radius, barrelCenter, barrelRadius))
                    {
                        m_EscapedBarrels.Add(barrel);
                    }
                }
            }
            catch (Exception) { /* ignored */ }
        }
        
        private void DieIfCollidesWithMonkey()
        {
            var monkey = m_Game.GetMonkey();
            var center = GetCenter();
            var radius = GetRadius();
            var monkeyCenter = monkey.GetCenter();
            var monkeySize = monkey.GetSize();

            if (Collisions2D.CheckCircleAndAxisAlignedRect(center, radius, monkeyCenter, monkeySize))
            {
                Die();
            }
        }
        
        private void WinIfCollidesWithPrincess()
        {
            var princess = m_Game.GetPrincess();
            var center = GetCenter();
            var radius = GetRadius();
            var princessCenter = princess.GetCenter();
            var princessSize = princess.GetSize();

            if (Collisions2D.CheckCircleAndAxisAlignedRect(center, radius, princessCenter, princessSize))
            {
                Win();
            }
        }

        private void Win()
        {
            m_State = PlayerState.Win;
            m_WinFrameIndex = m_FrameIndex;
            Stop();
        }
        
        private void Die()
        {
            m_State = PlayerState.Dead;
            Stop();
        }

        private void CollideWithGround()
        {
            if (m_VerticalVelocity > 0f)
            {
                m_IsGrounded = false;
                return;
            }

            var grounds = m_Game.GetGrounds();

            foreach (var ground in grounds)
            {
                const float rayDistance = 0.2f;
                var rayStart = (Vector2) transform.position + Vector2.up * 0.1f;
                var rayEnd = rayStart + Vector2.down * rayDistance;
                var groundCenter = ground.GetCenter();
                var groundSize = ground.GetSize();
                var groundTopLeft = new Vector2(groundCenter.x - groundSize.x * 0.5f, groundCenter.y + groundSize.y * 0.5f);
                var groundTopRight = new Vector2(groundCenter.x + groundSize.x * 0.5f, groundCenter.y + groundSize.y * 0.5f);

                if (Collisions2D.LineSegmentAndLineSegmentIntersection(rayStart, rayEnd, groundTopLeft, groundTopRight, out var point))
                {
                    m_IsGrounded = true;
                    m_VerticalVelocity = 0f;
                    transform.position = point;
                    m_LastGroundedY = point.y;
                }
            }
        }

        private void UseLadder()
        {
            if (m_State is PlayerState.Jump) return;
            
            var climbSpeed = m_Game.GetConfig().playerLadderClimbSpeed;
            var climbUp = m_Input.IsLadderUp();
            var climbDown = m_Input.IsLadderDown();
            var playerBottom = transform.position + Vector3.down * 0.03f;
            
            _animator.SetFloat("ladderClimbSpeed", (climbUp || climbDown) ? 1f : 0f);
            
            if (m_State is not PlayerState.ClimbLadder && climbUp)
            {
                var ladders = m_Game.GetLadders();

                foreach (var ladder in ladders)
                {
                    if (Collisions2D.CheckCircleAndAxisAlignedRect(playerBottom, 0f, ladder.GetBottomRectCenter(), ladder.GetBottomRectSize()))
                    {
                        m_State = PlayerState.ClimbLadder;
                        m_ClimbingLadder = ladder;
                    }
                }
            }
            
            if (m_State is not PlayerState.ClimbLadder && climbDown)
            {
                var ladders = m_Game.GetLadders();

                foreach (var ladder in ladders)
                {
                    if (Collisions2D.CheckCircleAndAxisAlignedRect(playerBottom, 0f, ladder.GetTopRectCenter(), ladder.GetTopRectSize()))
                    {
                        m_State = PlayerState.ClimbLadder;
                        m_ClimbingLadder = ladder;
                    }
                }
            }

            if (m_State is PlayerState.ClimbLadder)
            {
                if (!climbDown)
                {
                    var ladders = m_Game.GetLadders();

                    foreach (var ladder in ladders)
                    {
                        if (Collisions2D.CheckCircleAndAxisAlignedRect(playerBottom, 0f, ladder.GetTopRectCenter(), ladder.GetTopRectSize()))
                        {
                            m_State = PlayerState.Idle;
                            m_ClimbingLadder = null;
                        }
                    }
                }
                
                if (climbUp)
                {
                    var dist = m_Game.GetDeltaTime() * climbSpeed;
                    transform.position += Vector3.up * dist;
                } 
                
                else if (climbDown)
                {
                    var ladders = m_Game.GetLadders();

                    foreach (var ladder in ladders)
                    {
                        if (Collisions2D.CheckCircleAndAxisAlignedRect(playerBottom, 0f, ladder.GetBottomRectCenter(), ladder.GetBottomRectSize()))
                        {
                            m_State = PlayerState.Idle;
                            m_ClimbingLadder = null;
                        }
                    }

                    if (m_State is PlayerState.ClimbLadder)
                    {
                        var dist = m_Game.GetDeltaTime() * climbSpeed;
                        transform.position += Vector3.down * dist;
                    }
                }
            }
        }

        private bool IsPlaying()
        {
            return m_State is not PlayerState.Win && m_State is not PlayerState.Dead;
        }
        

        public void SetGame(DonkeyKongGame game)
        {
            m_Game = game;
        }

        public void SetPosition(Vector2 position)
        {
            transform.position = position;
            m_LastGroundedY = position.y;
        }

        public Vector2 GetCenter()
        {
            return (Vector2) transform.position + _offset;
        }
        
        public float GetRadius()
        {
            return _radius;
        }

        public void ResetState()
        {
            var startPosition = m_Game.GetStartPosition();
            m_State = PlayerState.Idle;
            m_LastGroundedY = startPosition.y;
            m_VerticalVelocity = 0f;
            m_IsGrounded = false;
            m_FrameIndex = -1;
            m_IsStop = false;
            m_MaxPathProgress = 0f;
            m_WinFrameIndex = 0;
            m_ClimbingLadder = null;
            m_EscapedBarrels.Clear();
            
            SetPosition(startPosition);
        }

        public IGeneticAlgorithmBrain GetBrain()
        {
            return m_Brain;
        }
        
        public void SetBrain(IGeneticAlgorithmBrain brain)
        {
            m_Brain = brain;
        }

        public void SetInput(IDonkeyKongPlayerInput input)
        {
            m_Input = input;
        }

        public bool IsDone()
        {
            if (m_IsStop) return true;
            return m_State is PlayerState.Win or PlayerState.Dead;
        }

        public int GetFrameIndex()
        {
            return Mathf.FloorToInt((float) m_FrameIndex / m_Game.GetFramesPerAction());
        }
        
        public void Stop()
        {
            if (m_IsStop) return;
            
            m_IsStop = true;
            OnAnyStop?.Invoke(this);
        }
        
        private void UpdateMaxPathProgress()
        {
            var progress = EvaluateCurrentPathProgress();
            if (progress > m_MaxPathProgress)
            {
                m_MaxPathProgress = progress;
            }
        }

        private float EvaluateCurrentPathProgress()
        {
            var position = (Vector2) transform.position;

            if (m_ClimbingLadder == null && !m_IsGrounded && position.y > m_LastGroundedY)
            {
                position.y = m_LastGroundedY;
            }

            return m_Game.GetPathProgress(position, m_ClimbingLadder);
        }

        public float GetFitness()
        {
            var currentProgress = EvaluateCurrentPathProgress();
            var pathProgress = currentProgress * 0.75f + m_MaxPathProgress * 0.25f;
            var barrelJumpBonus = Mathf.Min(m_EscapedBarrels.Count, 6) * 0.5f;
            var score = pathProgress + barrelJumpBonus;

            if (m_State is PlayerState.Dead)
            {
                score *= 0.75f;
            }

            var winBonus = m_State is PlayerState.Win
                ? 100f + 5000f / (1f + m_WinFrameIndex)
                : 0f;

            return score + winBonus + 0.05f;
        }
    }
}