namespace FastPekar.TelegramBot.Scenarios;

public class ScenarioContext
{
    public long UserId { get; set; }
    public ScenarioType CurrentScenario { get; set; }
    public string? CurrentStep { get; set; }
    public Dictionary<string, object> Data { get; set; } = new();

    public ScenarioContext(ScenarioType scenario)
    {
        CurrentScenario = scenario;
    }
}