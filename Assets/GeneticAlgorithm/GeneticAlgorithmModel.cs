using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

namespace GeneticAlgorithm
{
    public class GeneticAlgorithmModel
    {
        public event Action<int> OnGenerationNumberChanged;
        public event Action<int> OnGenerationEvaluated; 
        public event Action<int> OnBrainSizeChanged;


        private IGeneticAlgorithmEntity[] m_Population;
        private IGeneticAlgorithmEnvironment m_Environment;
        private GeneticAlgorithmParameters m_Parameters;
        private List<float> m_AverageFitnessValues;
        private List<float> m_BestFitnessValues;
        private int m_GenerationNumber;
        private float m_FitnessSum;
        private float[] m_FitnessValues;
        private bool m_ManualTerminate;
        private bool m_IsTerminated;
        
        
        public static GeneticAlgorithmModel New()
        {
            return new GeneticAlgorithmModel();
        }

        public GeneticAlgorithmModel SetEnvironment(IGeneticAlgorithmEnvironment environment)
        {
            m_Environment = environment;
            return this;
        }

        public GeneticAlgorithmModel SetParameters(GeneticAlgorithmParameters parameters)
        {
            m_Parameters = parameters;
            return this;
        }
        
        public void Train()
        {
            if (m_Parameters.isFrameDependent)
            {
                Application.targetFrameRate = -1;
            }
            
            m_Environment.OnSimulationDone += OnSimulationDone;
            m_Environment.Initialize(m_Parameters);

            m_Population = m_Environment.GetPopulationPool();
            m_FitnessValues = new float[m_Population.Length];
            CreateInitialPopulation();
            m_AverageFitnessValues = new List<float>();
            m_BestFitnessValues = new List<float>();
            SetGenerationNumber(1);
            OnBrainSizeChanged?.Invoke(m_Population[0].GetBrain().GetSize());
            
            m_Environment.Simulate();
        }

        public void LoadFromJson(string json)
        {
            if (m_Parameters.isFrameDependent)
            {
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = m_Parameters.framesPerSeconds;
                m_Parameters.stepsPerUpdate = 1;
            }
            
            var data = JsonUtility.FromJson<PopulationSaveData>(json);

            m_Parameters.populationCount = data.entities.Length;
            m_Environment.Initialize(m_Parameters);
            m_Population = m_Environment.GetPopulationPool();
            m_FitnessValues = new float[data.entities.Length];
            
            for (var i = 0; i < data.entities.Length; i++)
            {
                var entity = data.entities[i];
                var brain = m_Environment.CreateBrainWithSize(entity.actions.Length);

                for (var j = 0; j < entity.actions.Length; j++)
                {
                    brain.SetAction(entity.actions[j], j);
                }
                
                m_Population[i].SetBrain(brain);
            }
            
            m_AverageFitnessValues = data.averageFitnessValues.Take(data.generationNumber).ToList();
            m_BestFitnessValues = data.entities.Length > 0
                ? new List<float> { data.entities.Max(e => e.fitness) }
                : new List<float>();
            SetGenerationNumber(data.generationNumber);
            OnBrainSizeChanged?.Invoke(m_Population[0].GetBrain().GetSize());
            
            m_Environment.Simulate();
        }
        
        public void LoadFromJsonBestEntity(string json)
        {
            if (m_Parameters.isFrameDependent)
            {
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = m_Parameters.framesPerSeconds;
                m_Parameters.stepsPerUpdate = 1;
            }
            
            var data = JsonUtility.FromJson<PopulationSaveData>(json);

            m_Parameters.populationCount = 1;
            m_Environment.Initialize(m_Parameters);
            m_Population = m_Environment.GetPopulationPool();
            m_FitnessValues = new float[1];
            
            var entity = data.entities[0];
            var brain = m_Environment.CreateBrainWithSize(entity.actions.Length);

            for (var j = 0; j < entity.actions.Length; j++)
            {
                brain.SetAction(entity.actions[j], j);
            }
                
            m_Population[0].SetBrain(brain);
            
            m_AverageFitnessValues = data.averageFitnessValues.Take(1).ToList();
            m_BestFitnessValues = new List<float> { entity.fitness };
            SetGenerationNumber(data.generationNumber);
            OnBrainSizeChanged?.Invoke(m_Population[0].GetBrain().GetSize());
            
            m_Environment.Simulate();
        }

        [ContextMenu("Terminate")]
        public void ManualTerminate()
        {
            m_ManualTerminate = true;
        }

        public List<float> GetFitnessValues()
        {
            return m_AverageFitnessValues;
        }

        public float GetBestFitness()
        {
            return m_BestFitnessValues is { Count: > 0 }
                ? m_BestFitnessValues.Max()
                : 0f;
        }
        
        public PopulationSaveData GetCurrentPopulationSaveData()
        {
            var entities = new EntitySaveData[m_Population.Length];

            for (var i = 0; i < entities.Length; i++)
            {
                var brain = m_Population[i].GetBrain();
                var brainSize = brain.GetSize();
                var actions = new int[brainSize];

                for (var j = 0; j < actions.Length; j++)
                {
                    actions[j] = brain.GetAction(j);
                }
                entities[i] = new EntitySaveData()
                {
                    fitness = m_FitnessValues[i],
                    actions = actions
                };
            }

            return new PopulationSaveData()
            {
                generationNumber = m_GenerationNumber,
                averageFitnessValues = m_AverageFitnessValues,
                entities = entities
            };
        }


        private void OnSimulationDone()
        {
            if (!m_IsTerminated)
            { 
                CacheValues();
            }
            
            OnGenerationEvaluated?.Invoke(m_GenerationNumber + 1);
            
            if (m_IsTerminated) return;

            if (ShouldTerminate())
            {
                Terminate();
                return;
            }
            
            CreateNextPopulation();
            SetGenerationNumber(m_GenerationNumber + 1);
            OnBrainSizeChanged?.Invoke(m_Population[0].GetBrain().GetSize());
            m_Environment.ResetState();
            m_Environment.Simulate();
        }
        

        private void SetGenerationNumber(int value)
        {
            m_GenerationNumber = value;
            OnGenerationNumberChanged?.Invoke(value);
        }
        
        private void CreateInitialPopulation()
        {
            for (var i = 0; i < m_Parameters.populationCount; i++)
            {
                var brain = m_Environment.CreateBrainWithSize(m_Parameters.brainSize);
                m_Population[i].SetBrain(brain);
            }
        }

        private void Terminate()
        {
            m_IsTerminated = true;
            Debug.Log("terminated");
        }

        private bool ShouldTerminate()
        {
            if (TerminateIfManualTrigger()) return true;
            
            switch (m_Parameters.terminationCondition)
            {
                case TerminationConditionType.LowFitnessValueVariance:
                    return TerminateIfLowFitnessValueVariance();
                case TerminationConditionType.UntilGeneration:
                    return TerminateIfGenerationReached();
                case TerminationConditionType.UntilFitnessValue:
                    return TerminateIfFitnessValueReached();
                default:
                    return TerminateIfManualTrigger();
            }
        }

        private bool TerminateIfManualTrigger()
        {
            return m_ManualTerminate;
        }
        
        private bool TerminateIfLowFitnessValueVariance()
        {
            var threshold = m_Parameters.lowVarianceThreshold;
            var sampleCount = m_Parameters.lowVarianceSampleCount;

            if (sampleCount >= m_AverageFitnessValues.Count) return false;
            
            var sampleMean = m_AverageFitnessValues
                .TakeLast(sampleCount)
                .Average();
            var numerator = 0f;
            for (var i = m_AverageFitnessValues.Count - sampleCount; i < m_AverageFitnessValues.Count; i++)
            {
                var dif = m_AverageFitnessValues[i] - sampleMean;
                numerator += dif * dif;
            }

            var variance = numerator / (sampleCount - 1);
            var scaledVariance = variance * 1000000;

            Debug.Log(scaledVariance);
            
            return scaledVariance <= threshold;
        }

        private bool TerminateIfGenerationReached()
        {
            return m_GenerationNumber >= m_Parameters.generationThreshold;
        }

        private bool TerminateIfFitnessValueReached()
        {
            return m_AverageFitnessValues[^1] >= m_Parameters.fitnessValueThreshold;
        }

        private bool ShouldIncreaseBrainSize()
        {
            if (m_Parameters.isFixedBrainSize) return false;

            if (m_Parameters.brainSizeIncreaseCondition is BrainSizeIncreaseConditionType.PerXGeneration)
            {
                return m_GenerationNumber % m_Parameters.generationPerBrainSizeIncrease == 0;
            }

            return false;
        }
        
        private void CreateNextPopulation()
        {
            var eliteCount = Mathf.Clamp(Mathf.RoundToInt(m_Population.Length * m_Parameters.elitismRate), 0, m_Population.Length);
            var eliteIndices = Enumerable.Range(0, m_Population.Length)
                .OrderByDescending(i => m_FitnessValues[i])
                .Take(eliteCount)
                .ToArray();

            var nextBrains = new IGeneticAlgorithmBrain[m_Population.Length];

            for (var i = 0; i < eliteCount; i++)
            {
                nextBrains[i] = m_Population[eliteIndices[i]].GetBrain().Copy();
            }

            for (var i = eliteCount; i < m_Population.Length; i++)
            {
                nextBrains[i] = ReproduceNewBrainFromPopulation(m_Population, m_Parameters);
            }

            for (var i = 0; i < m_Population.Length; i++)
            {
                m_Population[i].SetBrain(nextBrains[i]);
                m_Population[i].ResetState();
            }

            if (ShouldIncreaseBrainSize())
            {
                foreach (var entity in m_Population)
                {
                    entity.GetBrain().IncreaseSize(m_Parameters.brainBatchSize);
                }
            }
        }

        private void CacheValues()
        {
            for (var i = 0; i < m_Population.Length; i++)
            {
                m_FitnessValues[i] = m_Population[i].GetFitness();
            }
            
            var averageFitness = m_FitnessValues.Average(e => e);
            var bestFitness = m_FitnessValues.Max();

            m_AverageFitnessValues.Add(averageFitness);
            m_BestFitnessValues.Add(bestFitness);
            m_FitnessSum = m_FitnessValues.Sum(e => e);
        }


        private IGeneticAlgorithmEntity SelectParent()
        {
            if (m_Parameters.parentSelectionOperator is ParentSelectionOperatorType.RouletteWheel)
            {
                return RouletteWheelSelection();
            }

            return RouletteWheelSelection();
        }
        
        private IGeneticAlgorithmEntity RouletteWheelSelection()
        {
            var value = Random.Range(0f, m_FitnessSum);
            var cumulative = 0f;

            for (var i = 0; i < m_Population.Length; i++)
            {
                var entity = m_Population[i];
                cumulative += m_FitnessValues[i];

                if (value <= cumulative)
                {
                    return entity;
                }
            }

            return m_Population[^1];
        }

        private IGeneticAlgorithmBrain Crossover(IGeneticAlgorithmBrain a, IGeneticAlgorithmBrain b)
        {
            if (m_Parameters.crossoverOperator is CrossoverOperatorType.SinglePoint)
            {
                return SinglePointCrossover(a, b);
            }

            return SinglePointCrossover(a, b);
        }
        
        private IGeneticAlgorithmBrain SinglePointCrossover(IGeneticAlgorithmBrain a, IGeneticAlgorithmBrain b)
        {
            var brain = a.Copy();
            var brainSize = brain.GetSize();
            var crossoverPoint = Random.Range(0, brainSize);
            
            for (var i = 0; i < brainSize; i++)
            {
                if (i < crossoverPoint)
                {
                    brain.SetAction(b.GetAction(i), i);
                }
            }

            return brain;
        }

        private IGeneticAlgorithmBrain ReproduceNewBrainFromPopulation(IGeneticAlgorithmEntity[] population, GeneticAlgorithmParameters parameters)
        {
            IGeneticAlgorithmBrain newBrain;
            var a = SelectParent().GetBrain();
            var b = SelectParent().GetBrain();
            int frontier;

            if (Random.Range(0f, 1f) <= parameters.crossoverRate)
            {
                newBrain = Crossover(a, b);
                frontier = Mathf.Max(a.GetLastUsedIndex(), b.GetLastUsedIndex());
            }
            else
            {
                var chosen = Random.Range(0f, 1f) <= 0.5f ? a : b;
                newBrain = chosen.Copy();
                frontier = chosen.GetLastUsedIndex();
            }

            if (m_Parameters.mutationOperator is MutationOperatorType.Random)
            {
                newBrain.Mutate(m_Parameters.mutationRate);
            }
            else if (m_Parameters.mutationOperator is MutationOperatorType.Frontier)
            {
                if (frontier < 0)
                {
                    frontier = newBrain.GetSize() - 1;
                }

                newBrain.MutateFrontier(m_Parameters.mutationRate, frontier, m_Parameters.frontierWindow);
            }

            return newBrain;
        }
    }
}