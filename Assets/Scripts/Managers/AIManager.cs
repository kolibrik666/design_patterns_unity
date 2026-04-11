
using System;

public class AIManager : Singleton<AIManager>
{
    private void OnEnable()
    {
        SetupAI();
    }
    
    private void SetupAI()
    {
        // Initialize AI components, behaviors, and settings
        // This could include setting up pathfinding, decision-making systems, etc.
        Console.WriteLine("AI Manager setup complete.");
    }
}
