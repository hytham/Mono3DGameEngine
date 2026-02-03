using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Text.Json;

namespace Mono3DGameEngine.AI.ContentGeneration
{
    /// <summary>
    /// AI-powered procedural content generation
    /// </summary>
    public class AIContentGenerator
    {
        private readonly IAIProvider _provider;

        public AIContentGenerator(IAIProvider provider = null)
        {
            _provider = provider ?? AIProviderFactory.GetDefaultProvider();
        }

        /// <summary>
        /// Generate a character backstory
        /// </summary>
        public async Task<string> GenerateCharacterBackstoryAsync(string characterName, string characterType)
        {
            var prompt = $"Create a compelling backstory for a character named '{characterName}' who is a {characterType}. ";
            prompt += "Keep it concise (3-4 sentences) and interesting.";

            var options = new AIRequestOptions
            {
                Temperature = 0.9f,
                MaxTokens = 200
            };

            return await _provider.GenerateTextAsync(prompt, options);
        }

        /// <summary>
        /// Generate quest or mission content
        /// </summary>
        public async Task<Quest> GenerateQuestAsync(string theme, DifficultyLevel difficulty)
        {
            var prompt = $"Generate a {difficulty} difficulty quest with theme: {theme}. ";
            prompt += "Provide: title, description, objectives (3-5), and reward suggestion. ";
            prompt += "Format as JSON with fields: title, description, objectives (array), reward.";

            var options = new AIRequestOptions
            {
                Temperature = 0.8f,
                MaxTokens = 400
            };

            var response = await _provider.GenerateTextAsync(prompt, options);
            
            try
            {
                // Extract JSON from response (it might have extra text)
                var jsonStart = response.IndexOf('{');
                var jsonEnd = response.LastIndexOf('}') + 1;
                if (jsonStart >= 0 && jsonEnd > jsonStart)
                {
                    var json = response.Substring(jsonStart, jsonEnd - jsonStart);
                    return JsonSerializer.Deserialize<Quest>(json);
                }
            }
            catch { }

            // Fallback quest if parsing fails
            return new Quest
            {
                Title = $"{theme} Quest",
                Description = response,
                Objectives = new List<string> { "Complete the quest" },
                Reward = "Experience points"
            };
        }

        /// <summary>
        /// Generate item description
        /// </summary>
        public async Task<string> GenerateItemDescriptionAsync(string itemName, string itemType)
        {
            var prompt = $"Write an evocative description for a {itemType} called '{itemName}'. ";
            prompt += "Include its appearance, material, and any unique features. Keep it 2-3 sentences.";

            var options = new AIRequestOptions
            {
                Temperature = 0.8f,
                MaxTokens = 150
            };

            return await _provider.GenerateTextAsync(prompt, options);
        }

        /// <summary>
        /// Generate location/area description
        /// </summary>
        public async Task<string> GenerateLocationDescriptionAsync(string locationName, string locationType)
        {
            var prompt = $"Describe a {locationType} called '{locationName}'. ";
            prompt += "Include atmosphere, notable features, and what a visitor might experience. 3-4 sentences.";

            var options = new AIRequestOptions
            {
                Temperature = 0.85f,
                MaxTokens = 200
            };

            return await _provider.GenerateTextAsync(prompt, options);
        }

        /// <summary>
        /// Generate enemy/creature attributes
        /// </summary>
        public async Task<EnemyData> GenerateEnemyAsync(string enemyType, int level)
        {
            var prompt = $"Create stats for a level {level} {enemyType} enemy. ";
            prompt += "Provide: name, description, health, attack, defense, special ability. ";
            prompt += "Format as JSON.";

            var options = new AIRequestOptions
            {
                Temperature = 0.7f,
                MaxTokens = 300
            };

            var response = await _provider.GenerateTextAsync(prompt, options);

            try
            {
                var jsonStart = response.IndexOf('{');
                var jsonEnd = response.LastIndexOf('}') + 1;
                if (jsonStart >= 0 && jsonEnd > jsonStart)
                {
                    var json = response.Substring(jsonStart, jsonEnd - jsonStart);
                    return JsonSerializer.Deserialize<EnemyData>(json);
                }
            }
            catch { }

            // Fallback
            return new EnemyData
            {
                Name = $"{enemyType} {level}",
                Description = response,
                Health = level * 50,
                Attack = level * 10,
                Defense = level * 5,
                SpecialAbility = "None"
            };
        }

        /// <summary>
        /// Generate dialogue lines for a situation
        /// </summary>
        public async Task<List<string>> GenerateDialogueLinesAsync(string situation, int count = 3)
        {
            var prompt = $"Generate {count} different dialogue lines for this situation: {situation}. ";
            prompt += "Each line should be distinct and appropriate. Number them 1, 2, 3, etc.";

            var options = new AIRequestOptions
            {
                Temperature = 0.9f,
                MaxTokens = 300
            };

            var response = await _provider.GenerateTextAsync(prompt, options);
            
            // Parse numbered lines
            var lines = new List<string>();
            var split = response.Split('\n');
            foreach (var line in split)
            {
                var trimmed = line.Trim();
                if (trimmed.Length > 2 && char.IsDigit(trimmed[0]))
                {
                    var colonIndex = trimmed.IndexOf(':');
                    if (colonIndex > 0)
                        lines.Add(trimmed.Substring(colonIndex + 1).Trim());
                }
            }

            return lines.Count > 0 ? lines : new List<string> { response };
        }

        /// <summary>
        /// Generate puzzle or riddle
        /// </summary>
        public async Task<Puzzle> GeneratePuzzleAsync(string theme)
        {
            var prompt = $"Create a puzzle with theme: {theme}. ";
            prompt += "Provide: question/riddle, answer, and 3 hints. Format as JSON.";

            var options = new AIRequestOptions
            {
                Temperature = 0.8f,
                MaxTokens = 300
            };

            var response = await _provider.GenerateTextAsync(prompt, options);

            try
            {
                var jsonStart = response.IndexOf('{');
                var jsonEnd = response.LastIndexOf('}') + 1;
                if (jsonStart >= 0 && jsonEnd > jsonStart)
                {
                    var json = response.Substring(jsonStart, jsonEnd - jsonStart);
                    return JsonSerializer.Deserialize<Puzzle>(json);
                }
            }
            catch { }

            return new Puzzle
            {
                Question = response,
                Answer = "Unknown",
                Hints = new List<string> { "Think carefully..." }
            };
        }
    }

    // Data structures for generated content
    public class Quest
    {
        public string Title { get; set; }
        public string Description { get; set; }
        public List<string> Objectives { get; set; }
        public string Reward { get; set; }
    }

    public class EnemyData
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public int Health { get; set; }
        public int Attack { get; set; }
        public int Defense { get; set; }
        public string SpecialAbility { get; set; }
    }

    public class Puzzle
    {
        public string Question { get; set; }
        public string Answer { get; set; }
        public List<string> Hints { get; set; }
    }

    public enum DifficultyLevel
    {
        Easy,
        Medium,
        Hard,
        Expert
    }
}
