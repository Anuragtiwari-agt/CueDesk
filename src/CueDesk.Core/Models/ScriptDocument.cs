using System.Text.Json.Serialization;

namespace CueDesk.Core.Models;

/// <summary>
/// Represents a user speaking script with optional structured meeting sections.
/// </summary>
public sealed class ScriptDocument
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Title { get; set; } = "Untitled Script";
    public string Category { get; set; } = "Daily Stand-up";
    public string Content { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? LastUsedAt { get; set; }
    public bool IsPinned { get; set; }

    [JsonIgnore]
    public int WordCount => CountWords(Content);

    public ScriptDocument CloneAsDuplicate(string? newTitle = null) => new()
    {
        Id = Guid.NewGuid().ToString("N"),
        Title = newTitle ?? $"{Title} (Copy)",
        Category = Category,
        Content = Content,
        CreatedAt = DateTimeOffset.UtcNow,
        UpdatedAt = DateTimeOffset.UtcNow,
        LastUsedAt = null,
        IsPinned = false
    };

    public static int CountWords(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return 0;

        int count = 0;
        bool inWord = false;
        foreach (char c in text)
        {
            if (char.IsWhiteSpace(c))
            {
                inWord = false;
            }
            else if (!inWord)
            {
                inWord = true;
                count++;
            }
        }
        return count;
    }
}

/// <summary>
/// Standard meeting categories for organizing scripts.
/// </summary>
public static class ScriptCategories
{
    public static readonly string[] Defaults =
    [
        "Daily Stand-up",
        "Scrum & Sprint Review",
        "Client Meeting",
        "Status Update",
        "Technical Discussion",
        "Presentation & Interview",
        "General"
    ];
}
