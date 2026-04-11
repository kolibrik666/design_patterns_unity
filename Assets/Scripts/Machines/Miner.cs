using UnityEngine;

public class Miner : BuildableObject
{
    public void Setup(MinerData data)
    {

    }
    
    public override void OnPlaced()
    {
        base.OnPlaced();
        // Initialize belt movement, connect to adjacent belts, etc.
        Debug.Log($"Conveyor belt placed at {GridPosition}");
    }

    public override void OnRemoved()
    {
        base.OnRemoved();
        // Clean up connections, stop movement, etc.
        Debug.Log($"Conveyor belt removed from {GridPosition}");
    }
    
    
    public record MinerData
    {
        public float MiningSpeed;
    }
}
