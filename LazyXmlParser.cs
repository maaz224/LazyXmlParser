using System;
using System.Collections.Generic;

public class LazyXmlParser
{
    public string lazyXmlJason(string xml)
    {
        // First, parse XML into a tree structure
        var root = ParseXmlToTree(xml);
        
        // Then convert the tree to JSON
        return ConvertToJson(root);
    }
    
    private XmlNode ParseXmlToTree(string xml)
    {
        // Remove whitespace between tags for easier parsing
        string cleanXml = System.Text.RegularExpressions.Regex.Replace(xml, @">\s+<", "><");
        
        var root = new XmlNode("root");
        var stack = new Stack<XmlNode>();
        stack.Push(root);
        
        int i = 0;
        while (i < cleanXml.Length)
        {
            if (cleanXml[i] == '<')
            {
                if (cleanXml[i + 1] == '/')
                {
                    // Closing tag
                    int end = cleanXml.IndexOf('>', i);
                    i = end + 1;
                    stack.Pop();
                }
                else
                {
                    // Opening tag
                    int end = cleanXml.IndexOf('>', i);
                    string tagContent = cleanXml.Substring(i + 1, end - i - 1);
                    
                    // Check if self-closing
                    bool isSelfClosing = tagContent.EndsWith("/");
                    if (isSelfClosing)
                    {
                        tagContent = tagContent.Substring(0, tagContent.Length - 1);
                    }
                    
                    // Parse tag name and attributes
                    string tagName;
                    string attributes = "";
                    int spaceIndex = tagContent.IndexOf(' ');
                    if (spaceIndex > 0)
                    {
                        tagName = tagContent.Substring(0, spaceIndex);
                        attributes = tagContent.Substring(spaceIndex + 1);
                    }
                    else
                    {
                        tagName = tagContent;
                    }
                    
                    var node = new XmlNode(tagName);
                    node.Attributes = ParseAttributesDict(attributes);
                    node.IsSelfClosing = isSelfClosing;
                    
                    stack.Peek().Children.Add(node);
                    
                    if (!isSelfClosing)
                    {
                        stack.Push(node);
                    }
                    
                    i = end + 1;
                }
            }
            else
            {
                // Text content (skip for now)
                int nextTag = cleanXml.IndexOf('<', i);
                i = nextTag;
            }
        }
        
        return root.Children[0]; // Return first child (skip root)
    }
    
    private Dictionary<string, string> ParseAttributesDict(string attrString)
    {
        var dict = new Dictionary<string, string>();
        if (string.IsNullOrWhiteSpace(attrString)) return dict;
        
        // Simple attribute parsing
        int i = 0;
        while (i < attrString.Length)
        {
            // Skip spaces
            while (i < attrString.Length && attrString[i] == ' ') i++;
            if (i >= attrString.Length) break;
            
            // Read key
            int keyStart = i;
            while (i < attrString.Length && attrString[i] != '=') i++;
            string key = attrString.Substring(keyStart, i - keyStart);
            
            // Skip '='
            i++;
            
            // Skip spaces
            while (i < attrString.Length && attrString[i] == ' ') i++;
            
            // Read quoted value
            char quote = attrString[i];
            i++;
            int valueStart = i;
            while (i < attrString.Length && attrString[i] != quote) i++;
            string value = attrString.Substring(valueStart, i - valueStart);
            i++;
            
            dict[key] = value;
        }
        
        return dict;
    }
    
    private string ConvertToJson(XmlNode node)
    {
        // Handle text nodes
        if (node.TagName == "#text")
        {
            return "\"" + EscapeJson(node.Attributes.GetValueOrDefault("value", "")) + "\"";
        }
        
        // Check if children are all the same tag name (array)
        bool isArray = false;
        if (node.Children.Count > 1)
        {
            string firstTag = node.Children[0].TagName;
            isArray = true;
            foreach (var child in node.Children)
            {
                if (child.TagName != firstTag)
                {
                    isArray = false;
                    break;
                }
            }
        }
        
        // Build JSON
        var parts = new List<string>();
        
        // Add attributes
        if (node.Attributes.Count > 0)
        {
            var attrParts = new List<string>();
            foreach (var attr in node.Attributes)
            {
                attrParts.Add($"\"{attr.Key}\": \"{EscapeJson(attr.Value)}\"");
            }
            parts.Add("\"_attributes\": {" + string.Join(",", attrParts) + "}");
        }
        
        // Add children
        if (isArray)
        {
            var arrayParts = new List<string>();
            foreach (var child in node.Children)
            {
                arrayParts.Add(ConvertToJson(child));
            }
            parts.Add($"\"{node.Children[0].TagName}\": [{string.Join(",", arrayParts)}]");
        }
        else
        {
            foreach (var child in node.Children)
            {
                parts.Add($"\"{child.TagName}\": {ConvertToJson(child)}");
            }
        }
        
        if (parts.Count == 0)
        {
            return "{}";
        }
        
        return "{" + string.Join(",", parts) + "}";
    }
    
    private string EscapeJson(string str)
    {
        return str.Replace("\\", "\\\\").Replace("\"", "\\\"");
    }
    
    private class XmlNode
    {
        public string TagName { get; set; }
        public Dictionary<string, string> Attributes { get; set; }
        public List<XmlNode> Children { get; set; }
        public bool IsSelfClosing { get; set; }
        
        public XmlNode(string tagName)
        {
            TagName = tagName;
            Attributes = new Dictionary<string, string>();
            Children = new List<XmlNode>();
            IsSelfClosing = false;
        }
    }
}
