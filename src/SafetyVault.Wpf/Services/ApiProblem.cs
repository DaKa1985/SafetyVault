namespace SafetyVault.Wpf.Services
{
    public record ApiProblem
    {
        public string? Title { get; init; }
        public string? Detail { get; init; }
    }
}