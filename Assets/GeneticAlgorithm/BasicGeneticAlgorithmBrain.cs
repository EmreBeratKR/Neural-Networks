using System.Collections.Generic;
using UnityEngine;

namespace GeneticAlgorithm
{
    public class BasicGeneticAlgorithmBrain : IGeneticAlgorithmBrain
    {
        public static BasicGeneticAlgorithmBrain New(int size, int actionTypeCount)
        {
            var brain = new BasicGeneticAlgorithmBrain
            {
                m_ActionTypeCount = actionTypeCount,
                m_Actions = new List<int>(size)
            };
            brain.AddRandomActions(size);
            return brain;
        }


        private int m_ActionTypeCount;
        private List<int> m_Actions;
        private int m_LastUsedIndex = -1;


        private void AddRandomActions(int count)
        {
            for (var i = 0; i < count; i++)
            {
                AddRandomAction();
            }
        }
        
        private void AddRandomAction()
        {
            var action = GetRandomAction();
            AddAction(action);
        }

        private int GetRandomAction()
        {
            return Random.Range(0, m_ActionTypeCount);
        }
        
        private void AddAction(int action)
        {
            m_Actions.Add(action);
        }

        
        public IGeneticAlgorithmBrain Copy()
        {
            var size = GetSize();
            var brain = New(size, m_ActionTypeCount);

            for (var i = 0; i < size; i++)
            {
                brain.SetAction(GetAction(i), i);
            }

            return brain;
        }
        
        public int GetSize()
        {
            return m_Actions.Count;
        }

        public void IncreaseSize(int value)
        {
            AddRandomActions(value);
        }

        public int GetAction(int index)
        {
            return m_Actions[index];
        }

        public void SetAction(int action, int index)
        {
            m_Actions[index] = action;
        }

        public int GetLastUsedIndex()
        {
            return m_LastUsedIndex;
        }

        public void MarkActionUsed(int index)
        {
            if (index > m_LastUsedIndex)
            {
                m_LastUsedIndex = index;
            }
        }
        
        public void Mutate(float rate)
        {
            var size = GetSize();
            for (var i = 0; i < size; i++)
            {
                if (Random.Range(0f, 1f) > rate) continue;
                
                m_Actions[i] = GetRandomAction();
            }
        }

        public void MutateFrontier(float rate, int frontierIndex, int frontierWindow)
        {
            var size = GetSize();
            if (size == 0) return;

            var window = frontierWindow > 0 ? frontierWindow : 20;
            var clampedFrontier = Mathf.Clamp(frontierIndex, 0, size - 1);
            var windowStart = Mathf.Max(0, clampedFrontier - window);

            var earlyRate = rate * 0.05f;
            var frontierRate = Mathf.Min(1f, rate * 2.5f);

            for (var i = 0; i < size; i++)
            {
                float effectiveRate;
                if (i < windowStart)
                {
                    effectiveRate = earlyRate;
                }
                else if (i <= clampedFrontier)
                {
                    effectiveRate = frontierRate;
                }
                else
                {
                    effectiveRate = rate;
                }

                if (Random.Range(0f, 1f) > effectiveRate) continue;

                m_Actions[i] = GetRandomAction();
            }
        }
    }
}