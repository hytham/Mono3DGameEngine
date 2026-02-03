using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Mono3DGameEngine.Graphics;

namespace Mono3DGameEngine.GameObjects;

/// <summary>
/// Character component for game characters (players, NPCs, enemies)
/// Manages character-specific features like animations, equipment, and materials
/// </summary>
public class Character : Scene.Component
{
    public string CharacterName { get; set; } = "Character";
    public CharacterType Type { get; set; } = CharacterType.NPC;
    
    // Health and stats
    public float Health { get; set; } = 100f;
    public float MaxHealth { get; set; } = 100f;
    public float Speed { get; set; } = 5.0f;
    
    // Visual components
    public Model CharacterModel { get; set; }
    public Dictionary<string, Material> BodyPartMaterials { get; private set; } = new Dictionary<string, Material>();
    
    // Equipment slots
    public Dictionary<string, Prop> Equipment { get; private set; } = new Dictionary<string, Prop>();
    
    private MeshRenderer _renderer;
    
    public override void Initialize()
    {
        // Get or add mesh renderer
        _renderer = GameObject.GetComponent<MeshRenderer>();
        if (_renderer == null && CharacterModel != null)
        {
            _renderer = GameObject.AddComponent<MeshRenderer>();
            _renderer.Model = CharacterModel;
        }
    }
    
    /// <summary>
    /// Set material for a specific body part
    /// </summary>
    public void SetBodyPartMaterial(string bodyPart, Material material)
    {
        BodyPartMaterials[bodyPart] = material;
    }
    
    /// <summary>
    /// Get material for a specific body part
    /// </summary>
    public Material GetBodyPartMaterial(string bodyPart)
    {
        BodyPartMaterials.TryGetValue(bodyPart, out Material material);
        return material;
    }
    
    /// <summary>
    /// Equip an item
    /// </summary>
    public void Equip(string slot, Prop prop)
    {
        Equipment[slot] = prop;
        
        // Attach prop to character
        if (prop != null && prop.GameObject != null)
        {
            prop.GameObject.Transform.SetParent(Transform);
        }
    }
    
    /// <summary>
    /// Unequip an item
    /// </summary>
    public void Unequip(string slot)
    {
        if (Equipment.TryGetValue(slot, out Prop prop))
        {
            if (prop != null && prop.GameObject != null)
            {
                prop.GameObject.Transform.SetParent(null);
            }
            Equipment.Remove(slot);
        }
    }
    
    /// <summary>
    /// Take damage
    /// </summary>
    public void TakeDamage(float amount)
    {
        Health -= amount;
        if (Health < 0) Health = 0;
        
        if (Health <= 0)
        {
            OnDeath();
        }
    }
    
    /// <summary>
    /// Heal character
    /// </summary>
    public void Heal(float amount)
    {
        Health += amount;
        if (Health > MaxHealth) Health = MaxHealth;
    }
    
    /// <summary>
    /// Called when character dies
    /// </summary>
    protected virtual void OnDeath()
    {
        // Override in derived classes
    }
    
    public override void Update(GameTime gameTime)
    {
        // Update equipment
        foreach (var item in Equipment.Values)
        {
            if (item != null)
            {
                item.Update(gameTime);
            }
        }
    }
}

/// <summary>
/// Character types
/// </summary>
public enum CharacterType
{
    Player,
    NPC,
    Enemy,
    Ally
}

/// <summary>
/// Prop component for interactive objects, items, and decorations
/// </summary>
public class Prop : Scene.Component
{
    public string PropName { get; set; } = "Prop";
    public PropType Type { get; set; } = PropType.Static;
    
    // Visual components
    public Model PropModel { get; set; }
    public Material Material { get; set; }
    
    // Interaction
    public bool IsInteractable { get; set; } = false;
    public float InteractionRange { get; set; } = 2.0f;
    
    // Physics
    public bool HasPhysics { get; set; } = false;
    public float Mass { get; set; } = 1.0f;
    
    private MeshRenderer _renderer;
    
    public override void Initialize()
    {
        // Get or add mesh renderer
        _renderer = GameObject.GetComponent<MeshRenderer>();
        if (_renderer == null && PropModel != null)
        {
            _renderer = GameObject.AddComponent<MeshRenderer>();
            _renderer.Model = PropModel;
            
            if (Material != null)
            {
                _renderer.Material = Material;
            }
        }
    }
    
    /// <summary>
    /// Set the material for this prop
    /// </summary>
    public void SetMaterial(Material material)
    {
        Material = material;
        if (_renderer != null)
        {
            _renderer.Material = material;
        }
    }
    
    /// <summary>
    /// Called when a character interacts with this prop
    /// </summary>
    public virtual void OnInteract(Character character)
    {
        // Override in derived classes
    }
    
    /// <summary>
    /// Check if a position is within interaction range
    /// </summary>
    public bool IsInRange(Vector3 position)
    {
        float distance = Vector3.Distance(Transform.Position, position);
        return distance <= InteractionRange;
    }
}

/// <summary>
/// Prop types
/// </summary>
public enum PropType
{
    Static,         // Non-moving decoration
    Dynamic,        // Can be moved
    Weapon,         // Weapon item
    Tool,           // Tool item
    Container,      // Storage container
    Door,           // Door/gate
    Button,         // Interactive button
    Collectible     // Collectible item
}

/// <summary>
/// Helper class for creating common character presets
/// </summary>
public static class CharacterFactory
{
    public static Character CreatePlayer(string name = "Player")
    {
        var playerObj = new Scene.GameObject(name);
        playerObj.Tag = "Player";
        
        var character = playerObj.AddComponent<Character>();
        character.CharacterName = name;
        character.Type = CharacterType.Player;
        character.Health = 100f;
        character.MaxHealth = 100f;
        character.Speed = 5.0f;
        
        // Default player materials
        character.SetBodyPartMaterial("Body", MaterialPresets.CreateSkin());
        character.SetBodyPartMaterial("Armor", MaterialPresets.CreateMetal());
        
        return character;
    }
    
    public static Character CreateEnemy(string name = "Enemy")
    {
        var enemyObj = new Scene.GameObject(name);
        enemyObj.Tag = "Enemy";
        
        var character = enemyObj.AddComponent<Character>();
        character.CharacterName = name;
        character.Type = CharacterType.Enemy;
        character.Health = 50f;
        character.MaxHealth = 50f;
        character.Speed = 4.0f;
        
        return character;
    }
    
    public static Character CreateNPC(string name = "NPC")
    {
        var npcObj = new Scene.GameObject(name);
        npcObj.Tag = "NPC";
        
        var character = npcObj.AddComponent<Character>();
        character.CharacterName = name;
        character.Type = CharacterType.NPC;
        character.Health = 100f;
        character.MaxHealth = 100f;
        character.Speed = 3.0f;
        
        return character;
    }
}

/// <summary>
/// Helper class for creating common prop presets
/// </summary>
public static class PropFactory
{
    public static Prop CreateWeapon(string name = "Sword", Material material = null)
    {
        var propObj = new Scene.GameObject(name);
        propObj.Tag = "Weapon";
        
        var prop = propObj.AddComponent<Prop>();
        prop.PropName = name;
        prop.Type = PropType.Weapon;
        prop.IsInteractable = true;
        
        if (material == null)
        {
            material = MaterialPresets.CreateMetal();
        }
        prop.Material = material;
        
        return prop;
    }
    
    public static Prop CreateContainer(string name = "Chest")
    {
        var propObj = new Scene.GameObject(name);
        propObj.Tag = "Container";
        
        var prop = propObj.AddComponent<Prop>();
        prop.PropName = name;
        prop.Type = PropType.Container;
        prop.IsInteractable = true;
        prop.Material = MaterialPresets.CreateWood();
        
        return prop;
    }
    
    public static Prop CreateCollectible(string name = "Coin", Color color = default)
    {
        if (color == default)
            color = Color.Gold;
        
        var propObj = new Scene.GameObject(name);
        propObj.Tag = "Collectible";
        
        var prop = propObj.AddComponent<Prop>();
        prop.PropName = name;
        prop.Type = PropType.Collectible;
        prop.IsInteractable = true;
        
        // Create emissive material for collectibles
        prop.Material = MaterialPresets.CreateEmissive(color, 0.5f);
        
        return prop;
    }
    
    public static Prop CreateDecoration(string name = "Decoration", Material material = null)
    {
        var propObj = new Scene.GameObject(name);
        propObj.Tag = "Decoration";
        
        var prop = propObj.AddComponent<Prop>();
        prop.PropName = name;
        prop.Type = PropType.Static;
        prop.IsInteractable = false;
        
        if (material != null)
        {
            prop.Material = material;
        }
        
        return prop;
    }
}
