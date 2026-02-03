using System;
using System.Collections.Generic;
using Mono3DGameEngine.Scene;

namespace Mono3DGameEngine.AI
{
    /// <summary>
    /// Factory for creating common AI-powered game objects
    /// </summary>
    public static class AIFactory
    {
        /// <summary>
        /// Create an AI-powered NPC
        /// </summary>
        public static GameObject CreateNPC(string name, string role, IAIProvider provider = null)
        {
            var npc = new GameObject(name);
            
            var aiNpc = npc.AddComponent<Components.AINpc>();
            aiNpc.Name = name;
            aiNpc.Role = role;
            aiNpc.Personality = DeterminePersonality(role);
            
            return npc;
        }

        /// <summary>
        /// Create a friendly villager NPC
        /// </summary>
        public static GameObject CreateVillager(string name, IAIProvider provider = null)
        {
            var npc = CreateNPC(name, "villager", provider);
            var aiNpc = npc.GetComponent<Components.AINpc>();
            aiNpc.Personality = "friendly and helpful";
            aiNpc.AwarenessRadius = 8f;
            
            return npc;
        }

        /// <summary>
        /// Create a merchant NPC
        /// </summary>
        public static GameObject CreateMerchant(string name, IAIProvider provider = null)
        {
            var npc = CreateNPC(name, "merchant", provider);
            var aiNpc = npc.GetComponent<Components.AINpc>();
            aiNpc.Personality = "shrewd and business-minded";
            aiNpc.Brain.Learn("I buy and sell goods");
            aiNpc.Brain.Learn("I always look for profit");
            
            return npc;
        }

        /// <summary>
        /// Create a guard NPC
        /// </summary>
        public static GameObject CreateGuard(string name, IAIProvider provider = null)
        {
            var npc = CreateNPC(name, "guard", provider);
            var aiNpc = npc.GetComponent<Components.AINpc>();
            aiNpc.Personality = "vigilant and protective";
            aiNpc.AwarenessRadius = 15f;
            aiNpc.Brain.Learn("I protect this area");
            aiNpc.Brain.Learn("I watch for threats");
            
            return npc;
        }

        /// <summary>
        /// Create a quest giver NPC
        /// </summary>
        public static GameObject CreateQuestGiver(string name, IAIProvider provider = null)
        {
            var npc = CreateNPC(name, "quest giver", provider);
            var aiNpc = npc.GetComponent<Components.AINpc>();
            aiNpc.Personality = "mysterious and wise";
            aiNpc.Brain.Learn("I have important tasks for adventurers");
            aiNpc.Brain.Goal = "Provide quests to worthy heroes";
            
            return npc;
        }

        /// <summary>
        /// Create an AI companion
        /// </summary>
        public static GameObject CreateCompanion(string name, IAIProvider provider = null)
        {
            var companion = CreateNPC(name, "companion", provider);
            var aiNpc = companion.GetComponent<Components.AINpc>();
            aiNpc.Personality = "loyal and supportive";
            aiNpc.AwarenessRadius = 20f;
            aiNpc.Brain.Goal = "Help and protect my ally";
            aiNpc.Brain.Learn("I follow the player");
            
            return companion;
        }

        /// <summary>
        /// Create an AI enemy with behavior tree
        /// </summary>
        public static GameObject CreateAIEnemy(string name, string enemyType, IAIProvider provider = null)
        {
            var enemy = new GameObject(name);
            
            var aiNpc = enemy.AddComponent<Components.AINpc>();
            aiNpc.Name = name;
            aiNpc.Role = enemyType;
            aiNpc.Personality = "aggressive and territorial";
            aiNpc.AwarenessRadius = 12f;

            // Add behavior tree
            var behaviorRoot = CreateEnemyBehaviorTree();
            var behaviorTree = enemy.AddComponent<Behaviors.BehaviorTree>();
            // Note: BehaviorTree will need refactoring to not take constructor param
            
            return enemy;
        }

        private static Behaviors.BehaviorNode CreateEnemyBehaviorTree()
        {
            // Simple enemy AI: Patrol -> Detect -> Chase -> Attack
            return new Behaviors.SelectorNode(
                // Try to attack if in range
                new Behaviors.SequenceNode(
                    new Behaviors.ConditionNode(tree => tree.GetValue<bool>("playerInRange")),
                    new Behaviors.ActionNode(tree => 
                    {
                        // Attack action
                        return Behaviors.NodeStatus.Success;
                    })
                ),
                // Otherwise patrol
                new Behaviors.ActionNode(tree =>
                {
                    // Patrol action
                    return Behaviors.NodeStatus.Running;
                })
            );
        }

        private static string DeterminePersonality(string role)
        {
            return role.ToLower() switch
            {
                "villager" => "friendly and simple",
                "merchant" => "shrewd and talkative",
                "guard" => "stern and vigilant",
                "quest giver" => "mysterious and wise",
                "companion" => "loyal and brave",
                "enemy" => "aggressive and dangerous",
                _ => "neutral"
            };
        }
    }
}
