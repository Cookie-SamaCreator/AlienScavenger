using UnityEngine;

public class WreckGenerationDebug : MonoBehaviour
{
    private void Start()
    {
        WreckGenerationConfig config =
            new(
                seed: 789513,
                gridSize: new GridSize(64, 32),
                structureType: StructureType.Ship,
                civilization: CivilizationType.Human,
                environment: EnvironmentType.DeepSpace);

        WreckGenerationContext context =
            new(config);

        IRandomProvider random =
            context.GetRandomStream(
                GenerationRandomStream.Structure);

        Debug.Log($"Seed : {context.Seed}");
        Debug.Log($"Grid : {context.Grid.Size}");

        Debug.Log(
            $"Random width : {random.NextInt(10, 30)}");

        Debug.Log(
            $"Random height : {random.NextInt(5, 15)}");

        Debug.Log(
            $"Structure : {context.Config.StructureType}");

        Debug.Log(
            $"Civilization : {context.Config.Civilization}");
    }
}