namespace GeneticAlgorithm
{
    public interface IGeneticAlgorithmBrain
    {
        IGeneticAlgorithmBrain Copy();
        int GetSize();
        void IncreaseSize(int value);
        int GetAction(int index);
        void SetAction(int action, int index);
        int GetLastUsedIndex();
        void MarkActionUsed(int index);
        void Mutate(float rate);
        void MutateFrontier(float rate, int frontierIndex, int frontierWindow);
    }
}