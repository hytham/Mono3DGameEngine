using Mono3DGameEngine.Plugins;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Mono3DGameEngine.Plugins.Common
{
    /// <summary>
    /// UI System plugin with HTML/CSS-based interface creation and rendering.
    /// </summary>
    [Plugin("ui-system", "UI System")]
    public class UISystemPlugin : Plugin
    {
        private Dictionary<string, UIDocument> documents;
        private UIDocument activeDocument;
        private SpriteBatch spriteBatch;
        private GraphicsDevice graphicsDevice;
        private Dictionary<string, SpriteFont> fonts;
        private Dictionary<string, Texture2D> textures;
        private Dictionary<string, Action<UIElement>> eventHandlers;
        private UIElement hoveredElement;
        private UIElement focusedElement;
        private MouseState previousMouseState;
        private KeyboardState previousKeyboardState;
        private Texture2D pixelTexture;

        protected override PluginMetadata CreateMetadata()
        {
            return new PluginMetadata
            {
                Id = "ui-system",
                Name = "UI System",
                Version = new Version(1, 0, 0),
                Author = "Engine Developer",
                Description = "HTML/CSS-based UI system for in-game and out-of-game interfaces",
                MinEngineVersion = new Version(1, 0, 0),
                Tags = { "UI", "HTML", "CSS", "Interface", "HUD" }
            };
        }

        public override void OnLoad(PluginContext context)
        {
            context.LogInfo("UI System plugin loading...");
            
            documents = new Dictionary<string, UIDocument>();
            fonts = new Dictionary<string, SpriteFont>();
            textures = new Dictionary<string, Texture2D>();
            eventHandlers = new Dictionary<string, Action<UIElement>>();
            
            graphicsDevice = context.GetSharedData<GraphicsDevice>("GraphicsDevice");
            if (graphicsDevice != null)
            {
                spriteBatch = new SpriteBatch(graphicsDevice);
                pixelTexture = CreatePixelTexture();
            }
            
            context.RegisterService("UISystem", this);
        }

        public override void OnInitialize(PluginContext context)
        {
            context.LogInfo("UI System initialized");
            context.Subscribe(OnUIEvent);
        }

        private Texture2D CreatePixelTexture()
        {
            var texture = new Texture2D(graphicsDevice, 1, 1);
            texture.SetData(new[] { Color.White });
            return texture;
        }

        private void OnUIEvent(PluginEvent evt)
        {
            if (evt.EventType == "LoadUI")
            {
                var id = evt.GetData<string>("Id");
                var html = evt.GetData<string>("HTML");
                var css = evt.GetData<string>("CSS");
                LoadUI(id, html, css);
            }
            else if (evt.EventType == "ShowUI")
            {
                var id = evt.GetData<string>("Id");
                ShowUI(id);
            }
            else if (evt.EventType == "HideUI")
            {
                HideUI();
            }
        }

        public override void OnUpdate(PluginContext context, float deltaTime)
        {
            if (activeDocument == null || !activeDocument.IsVisible) return;
            
            // Update input
            var mouseState = Mouse.GetState();
            var keyboardState = Keyboard.GetState();
            
            // Handle mouse hover and click
            HandleMouseInput(mouseState);
            
            // Handle keyboard input
            HandleKeyboardInput(keyboardState);
            
            previousMouseState = mouseState;
            previousKeyboardState = keyboardState;
        }

        private void HandleMouseInput(MouseState mouseState)
        {
            Vector2 mousePosition = new Vector2(mouseState.X, mouseState.Y);
            
            // Find element under mouse
            UIElement elementUnderMouse = FindElementAtPosition(activeDocument.Root, mousePosition);
            
            // Handle hover
            if (elementUnderMouse != hoveredElement)
            {
                if (hoveredElement != null)
                {
                    hoveredElement.IsHovered = false;
                    TriggerEvent(hoveredElement, "onmouseout");
                }
                
                hoveredElement = elementUnderMouse;
                
                if (hoveredElement != null)
                {
                    hoveredElement.IsHovered = true;
                    TriggerEvent(hoveredElement, "onmouseover");
                }
            }
            
            // Handle click
            if (mouseState.LeftButton == ButtonState.Pressed && 
                previousMouseState.LeftButton == ButtonState.Released)
            {
                if (hoveredElement != null)
                {
                    focusedElement = hoveredElement;
                    TriggerEvent(hoveredElement, "onclick");
                }
            }
        }

        private void HandleKeyboardInput(KeyboardState keyboardState)
        {
            if (focusedElement == null || focusedElement.TagName != "input") return;
            
            // Handle text input for focused input elements
            var pressedKeys = keyboardState.GetPressedKeys();
            foreach (var key in pressedKeys)
            {
                if (!previousKeyboardState.IsKeyDown(key))
                {
                    HandleKeyPress(focusedElement, key, keyboardState);
                }
            }
        }

        private void HandleKeyPress(UIElement element, Keys key, KeyboardState keyboardState)
        {
            bool shift = keyboardState.IsKeyDown(Keys.LeftShift) || keyboardState.IsKeyDown(Keys.RightShift);
            
            if (key == Keys.Back && element.TextContent.Length > 0)
            {
                element.TextContent = element.TextContent.Substring(0, element.TextContent.Length - 1);
            }
            else if (key == Keys.Space)
            {
                element.TextContent += " ";
            }
            else if (key >= Keys.A && key <= Keys.Z)
            {
                char c = (char)('a' + (key - Keys.A));
                if (shift) c = char.ToUpper(c);
                element.TextContent += c;
            }
            else if (key >= Keys.D0 && key <= Keys.D9 && !shift)
            {
                element.TextContent += (char)('0' + (key - Keys.D0));
            }
        }

        private UIElement FindElementAtPosition(UIElement element, Vector2 position)
        {
            if (element == null || !element.ComputedStyle.Visible) return null;
            
            // Check children first (front to back)
            for (int i = element.Children.Count - 1; i >= 0; i--)
            {
                var found = FindElementAtPosition(element.Children[i], position);
                if (found != null) return found;
            }
            
            // Check this element
            if (element.Bounds.Contains(position))
            {
                return element;
            }
            
            return null;
        }

        private void TriggerEvent(UIElement element, string eventName)
        {
            string handlerId = element.GetAttribute(eventName);
            if (!string.IsNullOrEmpty(handlerId) && eventHandlers.TryGetValue(handlerId, out var handler))
            {
                handler(element);
            }
        }

        // UI Document Management
        public void LoadUI(string id, string html, string css = "")
        {
            var document = new UIDocument
            {
                Id = id,
                HTML = html,
                CSS = css
            };
            
            // Parse HTML
            document.Root = ParseHTML(html);
            
            // Parse and apply CSS
            if (!string.IsNullOrEmpty(css))
            {
                var styles = ParseCSS(css);
                ApplyStyles(document.Root, styles);
            }
            
            // Calculate layout
            CalculateLayout(document.Root, new Rectangle(0, 0, graphicsDevice.Viewport.Width, graphicsDevice.Viewport.Height));
            
            documents[id] = document;
        }

        public void ShowUI(string id)
        {
            if (documents.TryGetValue(id, out var document))
            {
                activeDocument = document;
                activeDocument.IsVisible = true;
            }
        }

        public void HideUI()
        {
            if (activeDocument != null)
            {
                activeDocument.IsVisible = false;
            }
        }

        public void UnloadUI(string id)
        {
            if (activeDocument?.Id == id)
            {
                HideUI();
            }
            documents.Remove(id);
        }

        // HTML Parser
        private UIElement ParseHTML(string html)
        {
            try
            {
                // Wrap in root if not present
                if (!html.TrimStart().StartsWith("<"))
                {
                    html = $"<div>{html}</div>";
                }
                
                var doc = XDocument.Parse(html);
                return ParseElement(doc.Root);
            }
            catch
            {
                // Fallback: create simple div
                return new UIElement { TagName = "div", TextContent = html };
            }
        }

        private UIElement ParseElement(XElement xElement)
        {
            var element = new UIElement
            {
                TagName = xElement.Name.LocalName.ToLower()
            };
            
            // Parse attributes
            foreach (var attr in xElement.Attributes())
            {
                element.SetAttribute(attr.Name.LocalName, attr.Value);
            }
            
            // Parse children
            foreach (var child in xElement.Elements())
            {
                var childElement = ParseElement(child);
                childElement.Parent = element;
                element.Children.Add(childElement);
            }
            
            // Parse text content
            if (!xElement.HasElements && !string.IsNullOrWhiteSpace(xElement.Value))
            {
                element.TextContent = xElement.Value.Trim();
            }
            
            return element;
        }

        // CSS Parser
        private Dictionary<string, Dictionary<string, string>> ParseCSS(string css)
        {
            var styles = new Dictionary<string, Dictionary<string, string>>();
            
            // Simple CSS parser
            var rulePattern = @"([^{]+)\{([^}]+)\}";
            var matches = Regex.Matches(css, rulePattern);
            
            foreach (Match match in matches)
            {
                string selector = match.Groups[1].Value.Trim();
                string rulesText = match.Groups[2].Value;
                
                var properties = new Dictionary<string, string>();
                var propertyMatches = Regex.Matches(rulesText, @"([^:]+):([^;]+);?");
                
                foreach (Match propMatch in propertyMatches)
                {
                    string property = propMatch.Groups[1].Value.Trim();
                    string value = propMatch.Groups[2].Value.Trim();
                    properties[property] = value;
                }
                
                styles[selector] = properties;
            }
            
            return styles;
        }

        private void ApplyStyles(UIElement element, Dictionary<string, Dictionary<string, string>> styles)
        {
            // Apply tag styles
            if (styles.TryGetValue(element.TagName, out var tagStyles))
            {
                ApplyStyleProperties(element, tagStyles);
            }
            
            // Apply class styles
            string className = element.GetAttribute("class");
            if (!string.IsNullOrEmpty(className))
            {
                if (styles.TryGetValue("." + className, out var classStyles))
                {
                    ApplyStyleProperties(element, classStyles);
                }
            }
            
            // Apply id styles
            string id = element.GetAttribute("id");
            if (!string.IsNullOrEmpty(id))
            {
                if (styles.TryGetValue("#" + id, out var idStyles))
                {
                    ApplyStyleProperties(element, idStyles);
                }
            }
            
            // Apply inline styles
            string style = element.GetAttribute("style");
            if (!string.IsNullOrEmpty(style))
            {
                var inlineStyles = new Dictionary<string, string>();
                var propertyMatches = Regex.Matches(style, @"([^:]+):([^;]+);?");
                foreach (Match match in propertyMatches)
                {
                    inlineStyles[match.Groups[1].Value.Trim()] = match.Groups[2].Value.Trim();
                }
                ApplyStyleProperties(element, inlineStyles);
            }
            
            // Recursively apply to children
            foreach (var child in element.Children)
            {
                ApplyStyles(child, styles);
            }
        }

        private void ApplyStyleProperties(UIElement element, Dictionary<string, string> properties)
        {
            var style = element.ComputedStyle;
            
            foreach (var prop in properties)
            {
                switch (prop.Key.ToLower())
                {
                    case "width":
                        style.Width = ParseSize(prop.Value);
                        break;
                    case "height":
                        style.Height = ParseSize(prop.Value);
                        break;
                    case "background-color":
                    case "background":
                        style.BackgroundColor = ParseColor(prop.Value);
                        break;
                    case "color":
                        style.TextColor = ParseColor(prop.Value);
                        break;
                    case "font-size":
                        style.FontSize = ParseSize(prop.Value);
                        break;
                    case "padding":
                        style.Padding = ParseBox(prop.Value);
                        break;
                    case "margin":
                        style.Margin = ParseBox(prop.Value);
                        break;
                    case "border":
                        style.BorderWidth = ParseSize(prop.Value.Split(' ')[0]);
                        if (prop.Value.Contains("solid"))
                        {
                            var parts = prop.Value.Split(' ');
                            if (parts.Length > 2)
                                style.BorderColor = ParseColor(parts[2]);
                        }
                        break;
                    case "border-radius":
                        style.BorderRadius = ParseSize(prop.Value);
                        break;
                    case "position":
                        style.Position = prop.Value.ToLower();
                        break;
                    case "left":
                        style.Left = ParseSize(prop.Value);
                        break;
                    case "top":
                        style.Top = ParseSize(prop.Value);
                        break;
                    case "right":
                        style.Right = ParseSize(prop.Value);
                        break;
                    case "bottom":
                        style.Bottom = ParseSize(prop.Value);
                        break;
                    case "display":
                        style.Visible = prop.Value.ToLower() != "none";
                        break;
                    case "text-align":
                        style.TextAlign = prop.Value.ToLower();
                        break;
                    case "opacity":
                        style.Opacity = float.Parse(prop.Value);
                        break;
                }
            }
        }

        private float ParseSize(string value)
        {
            if (value.EndsWith("px"))
                return float.Parse(value.Replace("px", ""));
            if (value.EndsWith("%"))
                return float.Parse(value.Replace("%", "")) / 100f;
            return float.TryParse(value, out float result) ? result : 0f;
        }

        private Color ParseColor(string value)
        {
            value = value.Trim().ToLower();
            
            // Named colors
            if (value == "red") return Color.Red;
            if (value == "green") return Color.Green;
            if (value == "blue") return Color.Blue;
            if (value == "white") return Color.White;
            if (value == "black") return Color.Black;
            if (value == "yellow") return Color.Yellow;
            if (value == "gray" || value == "grey") return Color.Gray;
            if (value == "transparent") return Color.Transparent;
            
            // Hex colors
            if (value.StartsWith("#"))
            {
                value = value.Substring(1);
                if (value.Length == 6)
                {
                    int r = Convert.ToInt32(value.Substring(0, 2), 16);
                    int g = Convert.ToInt32(value.Substring(2, 2), 16);
                    int b = Convert.ToInt32(value.Substring(4, 2), 16);
                    return new Color(r, g, b);
                }
            }
            
            // RGB/RGBA
            if (value.StartsWith("rgb"))
            {
                var numbers = Regex.Match(value, @"\(([^)]+)\)").Groups[1].Value.Split(',');
                if (numbers.Length >= 3)
                {
                    int r = int.Parse(numbers[0].Trim());
                    int g = int.Parse(numbers[1].Trim());
                    int b = int.Parse(numbers[2].Trim());
                    int a = numbers.Length > 3 ? int.Parse(numbers[3].Trim()) : 255;
                    return new Color(r, g, b, a);
                }
            }
            
            return Color.White;
        }

        private Rectangle ParseBox(string value)
        {
            var parts = value.Split(' ');
            if (parts.Length == 1)
            {
                int all = (int)ParseSize(parts[0]);
                return new Rectangle(all, all, all, all);
            }
            else if (parts.Length == 4)
            {
                return new Rectangle(
                    (int)ParseSize(parts[3]), // left
                    (int)ParseSize(parts[0]), // top
                    (int)ParseSize(parts[1]), // right
                    (int)ParseSize(parts[2])  // bottom
                );
            }
            return Rectangle.Empty;
        }

        // Layout Engine
        private void CalculateLayout(UIElement element, Rectangle parentBounds)
        {
            if (element == null) return;
            
            var style = element.ComputedStyle;
            
            // Calculate element size
            int width = style.Width > 0 && style.Width <= 1 
                ? (int)(parentBounds.Width * style.Width)
                : (int)style.Width;
            
            int height = style.Height > 0 && style.Height <= 1
                ? (int)(parentBounds.Height * style.Height)
                : (int)style.Height;
            
            // Default sizes for certain elements
            if (width == 0)
            {
                if (element.TagName == "button")
                    width = 100;
                else
                    width = parentBounds.Width;
            }
            
            if (height == 0)
            {
                if (element.TagName == "button")
                    height = 40;
                else if (element.TagName == "input")
                    height = 30;
                else if (!string.IsNullOrEmpty(element.TextContent))
                    height = 20;
                else
                    height = parentBounds.Height;
            }
            
            // Calculate position
            int x = parentBounds.X + style.Margin.X;
            int y = parentBounds.Y + style.Margin.Y;
            
            if (style.Position == "absolute")
            {
                if (style.Left > 0) x = (int)style.Left;
                if (style.Top > 0) y = (int)style.Top;
            }
            
            element.Bounds = new Rectangle(x, y, width, height);
            
            // Layout children
            int childY = y + style.Padding.Y;
            foreach (var child in element.Children)
            {
                Rectangle childParentBounds = new Rectangle(
                    x + style.Padding.X,
                    childY,
                    width - style.Padding.X - style.Padding.Width,
                    height - childY + y
                );
                
                CalculateLayout(child, childParentBounds);
                childY += child.Bounds.Height + child.ComputedStyle.Margin.Height;
            }
        }

        // Rendering
        public void Render()
        {
            if (activeDocument == null || !activeDocument.IsVisible) return;
            
            spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
            RenderElement(activeDocument.Root);
            spriteBatch.End();
        }

        private void RenderElement(UIElement element)
        {
            if (element == null || !element.ComputedStyle.Visible) return;
            
            var style = element.ComputedStyle;
            var bounds = element.Bounds;
            
            // Apply opacity
            Color bgColor = style.BackgroundColor * style.Opacity;
            Color textColor = style.TextColor * style.Opacity;
            
            // Render background
            if (bgColor.A > 0)
            {
                spriteBatch.Draw(pixelTexture, bounds, bgColor);
            }
            
            // Render border
            if (style.BorderWidth > 0)
            {
                DrawBorder(bounds, (int)style.BorderWidth, style.BorderColor);
            }
            
            // Render hover state
            if (element.IsHovered && element.TagName == "button")
            {
                spriteBatch.Draw(pixelTexture, bounds, Color.White * 0.2f);
            }
            
            // Render text content
            if (!string.IsNullOrEmpty(element.TextContent))
            {
                RenderText(element);
            }
            
            // Render children
            foreach (var child in element.Children)
            {
                RenderElement(child);
            }
        }

        private void RenderText(UIElement element)
        {
            var font = GetDefaultFont();
            if (font == null) return;
            
            var bounds = element.Bounds;
            var style = element.ComputedStyle;
            
            Vector2 textSize = font.MeasureString(element.TextContent);
            Vector2 position = new Vector2(bounds.X + style.Padding.X, bounds.Y + style.Padding.Y);
            
            // Text alignment
            if (style.TextAlign == "center")
            {
                position.X = bounds.X + (bounds.Width - textSize.X) / 2;
            }
            else if (style.TextAlign == "right")
            {
                position.X = bounds.Right - textSize.X - style.Padding.Width;
            }
            
            // Vertical center for buttons
            if (element.TagName == "button" || element.TagName == "input")
            {
                position.Y = bounds.Y + (bounds.Height - textSize.Y) / 2;
            }
            
            spriteBatch.DrawString(font, element.TextContent, position, style.TextColor * style.Opacity);
        }

        private void DrawBorder(Rectangle bounds, int width, Color color)
        {
            // Top
            spriteBatch.Draw(pixelTexture, new Rectangle(bounds.X, bounds.Y, bounds.Width, width), color);
            // Bottom
            spriteBatch.Draw(pixelTexture, new Rectangle(bounds.X, bounds.Bottom - width, bounds.Width, width), color);
            // Left
            spriteBatch.Draw(pixelTexture, new Rectangle(bounds.X, bounds.Y, width, bounds.Height), color);
            // Right
            spriteBatch.Draw(pixelTexture, new Rectangle(bounds.Right - width, bounds.Y, width, bounds.Height), color);
        }

        // Event Handling
        public void RegisterEventHandler(string handlerId, Action<UIElement> handler)
        {
            eventHandlers[handlerId] = handler;
        }

        public void UnregisterEventHandler(string handlerId)
        {
            eventHandlers.Remove(handlerId);
        }

        // Resource Management
        public void LoadFont(string id, SpriteFont font)
        {
            fonts[id] = font;
        }

        public void LoadTexture(string id, Texture2D texture)
        {
            textures[id] = texture;
        }

        private SpriteFont GetDefaultFont()
        {
            return fonts.Values.FirstOrDefault();
        }

        // Query
        public UIElement GetElementById(string id)
        {
            return FindElementById(activeDocument?.Root, id);
        }

        private UIElement FindElementById(UIElement element, string id)
        {
            if (element == null) return null;
            if (element.GetAttribute("id") == id) return element;
            
            foreach (var child in element.Children)
            {
                var found = FindElementById(child, id);
                if (found != null) return found;
            }
            
            return null;
        }

        public override void OnUnload(PluginContext context)
        {
            documents.Clear();
            fonts.Clear();
            textures.Clear();
            eventHandlers.Clear();
            spriteBatch?.Dispose();
            pixelTexture?.Dispose();
            
            context.UnregisterService("UISystem");
            context.LogInfo("UI System unloaded");
        }
    }

    public class UIDocument
    {
        public string Id { get; set; }
        public string HTML { get; set; }
        public string CSS { get; set; }
        public UIElement Root { get; set; }
        public bool IsVisible { get; set; }
    }

    public class UIElement
    {
        public string TagName { get; set; }
        public string TextContent { get; set; } = "";
        public List<UIElement> Children { get; set; } = new List<UIElement>();
        public UIElement Parent { get; set; }
        public Dictionary<string, string> Attributes { get; set; } = new Dictionary<string, string>();
        public UIStyle ComputedStyle { get; set; } = new UIStyle();
        public Rectangle Bounds { get; set; }
        public bool IsHovered { get; set; }
        
        public string GetAttribute(string name) => Attributes.TryGetValue(name, out var value) ? value : null;
        public void SetAttribute(string name, string value) => Attributes[name] = value;
    }

    public class UIStyle
    {
        public float Width { get; set; }
        public float Height { get; set; }
        public Color BackgroundColor { get; set; } = Color.Transparent;
        public Color TextColor { get; set; } = Color.White;
        public float FontSize { get; set; } = 16;
        public Rectangle Padding { get; set; } = Rectangle.Empty;
        public Rectangle Margin { get; set; } = Rectangle.Empty;
        public float BorderWidth { get; set; }
        public Color BorderColor { get; set; } = Color.White;
        public float BorderRadius { get; set; }
        public string Position { get; set; } = "relative";
        public float Left { get; set; }
        public float Top { get; set; }
        public float Right { get; set; }
        public float Bottom { get; set; }
        public bool Visible { get; set; } = true;
        public string TextAlign { get; set; } = "left";
        public float Opacity { get; set; } = 1f;
    }
}
