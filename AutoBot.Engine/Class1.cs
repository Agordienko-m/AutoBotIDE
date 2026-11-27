using System;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis.CSharp.Scripting;
using Microsoft.CodeAnalysis.Scripting;
using AutoBot.Core;

namespace AutoBot.Engine
{
    public class ScriptContext
    {
        public Action<string> Log { get; set; } = msg => Console.WriteLine(msg);

        public CancellationToken Token { get; set; } = CancellationToken.None;

        /// <summary>
        /// Global variable storage for scripts.
        /// </summary>
        public Dictionary<string, object> Vars { get; set; } = new Dictionary<string, object>();

        /// <summary>
        /// Sets a variable value.
        /// </summary>
        /// <param name="name">Variable name.</param>
        /// <param name="value">Variable value.</param>
        public void SetVar(string name, object value)
        {
            Vars[name] = value;
        }

        /// <summary>
        /// Gets an integer variable value, returns default if not found.
        /// </summary>
        /// <param name="name">Variable name.</param>
        /// <param name="defaultValue">Default value if not found.</param>
        /// <returns>Variable value or default.</returns>
        public int GetInt(string name, int defaultValue = 0)
        {
            return Vars.ContainsKey(name) ? Convert.ToInt32(Vars[name]) : defaultValue;
        }

        /// <summary>
        /// Gets a string variable value, returns default if not found.
        /// </summary>
        /// <param name="name">Variable name.</param>
        /// <param name="defaultValue">Default value if not found.</param>
        /// <returns>Variable value or default.</returns>
        public string GetStr(string name, string defaultValue = "")
        {
            return Vars.ContainsKey(name) ? Vars[name]?.ToString() ?? defaultValue : defaultValue;
        }

        /// <summary>
        /// Gets a variable value, returns default if not found.
        /// </summary>
        /// <param name="name">Variable name.</param>
        /// <param name="defaultValue">Default value if not found.</param>
        /// <returns>Variable value or default.</returns>
        public object GetVar(string name, object defaultValue = null)
        {
            return Vars.ContainsKey(name) ? Vars[name] : defaultValue;
        }

        public void Click(int x, int y)
        {
            Log($"Click({x}, {y})");
            Token.ThrowIfCancellationRequested();
            BotAPI.Click(x, y, Token);
        }

        public void RightClick(int x, int y)
        {
            Log($"RightClick({x}, {y})");
            Token.ThrowIfCancellationRequested();
            BotAPI.RightClick(x, y, Token);
        }

        public void MoveTo(int x, int y)
        {
            Log($"MoveTo({x}, {y})");
            Token.ThrowIfCancellationRequested();
            BotAPI.MoveTo(x, y);
        }

        public void Sleep(int ms)
        {
            Log($"Sleep({ms}ms)");
            Token.ThrowIfCancellationRequested();
            BotAPI.Sleep(ms, Token);
            Token.ThrowIfCancellationRequested();
        }

        public bool FindImage(string path, double threshold = 0.85, int x1 = 0, int y1 = 0, int x2 = 0, int y2 = 0)
        {
            Log($"FindImage({path}, {threshold})");
            Token.ThrowIfCancellationRequested();
            return BotAPI.FindImage(path, out _, out _, threshold, x1, y1, x2, y2, Token);
        }

        public bool FindImageAndClick(string path, double threshold = 0.85, int offsetX = 0, int offsetY = 0)
        {
            Log($"FindImageAndClick({path})");
            Token.ThrowIfCancellationRequested();
            return BotAPI.FindImageAndClick(path, threshold, offsetX, offsetY, Token);
        }
        public bool CheckColor(int x, int y, string hexColor, int tolerance = 10)
        {
            Log($"CheckColor({x}, {y}, {hexColor})");
            Token.ThrowIfCancellationRequested();
            return BotAPI.CheckColor(x, y, hexColor, tolerance);
        }


        public List<System.Drawing.Point> FindAllImages(string path, double threshold = 0.85)
        {
            Log($"FindAllImages({path})");
            Token.ThrowIfCancellationRequested();
            return BotAPI.FindAllImages(path, threshold, Token);
        }


        public void KeyPress(byte key)
        {
            Log($"KeyPress({key})");
            Token.ThrowIfCancellationRequested();
            BotAPI.KeyPress(key, Token);
        }

        public void KeyPress(string keyName)
        {
            Log($"KeyPress(\"{keyName}\")");
            Token.ThrowIfCancellationRequested();
            BotAPI.KeyPress(keyName, Token);
        }

        public void TypeText(string text)
        {
            Log($"TypeText(\"{text}\")");
            Token.ThrowIfCancellationRequested();
            BotAPI.TypeText(text, Token);
        }
    }

    public static class ScriptEngine
    {
        public static async Task<bool> RunScriptAsync(string code, ScriptContext context, System.Threading.CancellationToken cancellationToken = default)
        {
            var options = ScriptOptions.Default
                .AddReferences(typeof(BotAPI).Assembly, typeof(ScriptContext).Assembly)
                .AddImports("System", "System.Threading", "AutoBot.Core");

            try
            {
                var script = CSharpScript.Create(code, options, globalsType: typeof(ScriptContext));
                var state = await script.RunAsync(context, cancellationToken);
                return true;
            }
            catch (OperationCanceledException)
            {
                context.Log("Script execution was canceled.");
                throw;
            }
            catch (Exception ex)
            {
                context.Log($"Script Error: {ex.Message}");
                return false;
            }
        }

        public static string TranslateGraphToCode(string graphJsonOrPlaceholder)
        {
            return @"
// Generated C# code from visual graph
if (FindImage(""Templates/button_ok.png"", 0.85))
{
    Log(""Button found via visual graph!"");
    FindImageAndClick(""Templates/button_ok.png"", 0.85, 0, 0);
}
";
        }

        public static string TranslateGraph(List<GraphNode> nodes, List<GraphConnection> connections, List<(string Name, List<GraphNode> Nodes, List<GraphConnection> Connections)>? subFunctions = null)
        {
            return GraphTranslator.Translate(nodes, connections, subFunctions);
        }
    public class GraphNode
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string Type { get; set; } // Start, Click, Sleep, FindImage, CheckColor, Log
        public Dictionary<string, object> Properties { get; set; } = new();
    }

    public class GraphConnection
    {
        public string SourceNodeId { get; set; }
        public string SourcePort { get; set; } // Next, True, False
        public string TargetNodeId { get; set; }
        public string TargetPort { get; set; } // In
    }

    public static class GraphTranslator
    {
        private static int _loopCounter;

        public static string Translate(List<GraphNode> nodes, List<GraphConnection> connections, List<(string Name, List<GraphNode> Nodes, List<GraphConnection> Connections)>? subFunctions = null)
        {
            if (nodes == null || nodes.Count == 0)
                return "// No nodes in graph";

            var nodeMap = nodes.ToDictionary(n => n.Id, n => n);
            var startNode = nodes.FirstOrDefault(n => n.Type == "Start");
            if (startNode == null)
                return "// Error: StartNode not found in graph";

            var outEdges = new Dictionary<string, Dictionary<string, string>>();
            foreach (var conn in connections)
            {
                if (!outEdges.ContainsKey(conn.SourceNodeId))
                    outEdges[conn.SourceNodeId] = new Dictionary<string, string>();
                outEdges[conn.SourceNodeId][conn.SourcePort] = conn.TargetNodeId;
            }

            var inDegree = new Dictionary<string, int>();
            foreach (var conn in connections)
            {
                inDegree[conn.TargetNodeId] = inDegree.TryGetValue(conn.TargetNodeId, out int deg) ? deg + 1 : 1;
            }

            var visited = new HashSet<string>();
            var recursionStack = new HashSet<string>();
            var labels = new Dictionary<string, string>();
            int labelCounter = 1;

            foreach (var node in nodes)
            {
                if (inDegree.TryGetValue(node.Id, out int deg) && deg > 1 && !labels.ContainsKey(node.Id))
                {
                    labels[node.Id] = $"Label_{labelCounter++}";
                }
            }

            var code = new System.Text.StringBuilder();
            code.AppendLine("// Generated C# code from Visual Graph (AutoBotIDE)");
            code.AppendLine("Log(\"Starting graph script...\");");

            void Traverse(string currentNodeId, int indentLevel)
            {
                if (string.IsNullOrEmpty(currentNodeId) || !nodeMap.ContainsKey(currentNodeId))
                    return;

                string indent = new string(' ', indentLevel * 4);
                var node = nodeMap[currentNodeId];

                if (recursionStack.Contains(currentNodeId))
                {
                    if (!labels.ContainsKey(currentNodeId))
                    {
                        labels[currentNodeId] = $"Label_{labelCounter++}";
                    }
                    code.AppendLine($"{indent}goto {labels[currentNodeId]};");
                    return;
                }

                if (labels.TryGetValue(currentNodeId, out string label))
                {
                    if (visited.Contains(currentNodeId))
                    {
                        code.AppendLine($"{indent}goto {label};");
                        return;
                    }
                    code.AppendLine($"{indent}{label}:");
                }

                recursionStack.Add(currentNodeId);
                visited.Add(currentNodeId);

                string GetProp(string key, string defaultValue = "")
                {
                    if (node.Properties.TryGetValue(key, out var val) && val != null)
                        return val.ToString();
                    return defaultValue;
                }

                int GetPropInt(string key, int defaultValue = 0)
                {
                    if (node.Properties.TryGetValue(key, out var val))
                    {
                        if (val is int i) return i;
                        if (int.TryParse(val.ToString(), out int parsed)) return parsed;
                    }
                    return defaultValue;
                }

                double GetPropDouble(string key, double defaultValue = 0.85)
                {
                    if (node.Properties.TryGetValue(key, out var val))
                    {
                        if (val is double d) return d;
                        if (double.TryParse(val.ToString(), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out double parsed)) return parsed;
                    }
                    return defaultValue;
                }

                bool GetPropBool(string key, bool defaultValue = false)
                {
                    if (node.Properties.TryGetValue(key, out var val))
                    {
                        if (val is bool b) return b;
                        if (bool.TryParse(val.ToString(), out bool parsed)) return parsed;
                    }
                    return defaultValue;
                }
                switch (node.Type)
                {
                    case "Start":
                        if (outEdges.TryGetValue(node.Id, out var startOut) && startOut.TryGetValue("Next", out var nextId))
                        {
                            Traverse(nextId, indentLevel);
                        }
                        break;

                    case "Click":
                        int cx = GetPropInt("X");
                        int cy = GetPropInt("Y");
                        string btn = GetProp("Button", "Left");
                        if (btn.Equals("Right", StringComparison.OrdinalIgnoreCase))
                        {
                            code.AppendLine($"{indent}RightClick({cx}, {cy});");
                        }
                        else
                        {
                            code.AppendLine($"{indent}Click({cx}, {cy});");
                        }
                        if (outEdges.TryGetValue(node.Id, out var clickOut) && clickOut.TryGetValue("Next", out var clickNext))
                        {
                            Traverse(clickNext, indentLevel);
                        }
                        break;

                    case "Sleep":
                        int ms = GetPropInt("Milliseconds", 1000);
                        code.AppendLine($"{indent}Sleep({ms});");
                        if (outEdges.TryGetValue(node.Id, out var sleepOut) && sleepOut.TryGetValue("Next", out var sleepNext))
                        {
                            Traverse(sleepNext, indentLevel);
                        }
                        break;

                    case "Log":
                        string msg = GetProp("Message", "Log message");
                        code.AppendLine($"{indent}Log(\"{msg}\");");
                        if (outEdges.TryGetValue(node.Id, out var logOut) && logOut.TryGetValue("Next", out var logNext))
                        {
                            Traverse(logNext, indentLevel);
                        }
                        break;

                    case "FindImage":
                        string path = GetProp("TemplatePath", "Templates/button.png").Replace("\\", "/");
                        double threshold = GetPropDouble("Threshold", 0.85);
                        bool clickIfFound = GetPropBool("ClickIfFound", true);

                        code.AppendLine($"{indent}if (FindImage(\"{path}\", {threshold.ToString(System.Globalization.CultureInfo.InvariantCulture)}))");
                        code.AppendLine($"{indent}{{");
                        if (clickIfFound)
                        {
                            code.AppendLine($"{indent}    FindImageAndClick(\"{path}\", {threshold.ToString(System.Globalization.CultureInfo.InvariantCulture)});");
                        }
                        
                        if (outEdges.TryGetValue(node.Id, out var fiOut) && fiOut.TryGetValue("True", out var trueNext))
                        {
                            Traverse(trueNext, indentLevel + 1);
                        }
                        code.AppendLine($"{indent}}}");
                        code.AppendLine($"{indent}else");
                        code.AppendLine($"{indent}{{");
                        if (outEdges.TryGetValue(node.Id, out var fiOut2) && fiOut2.TryGetValue("False", out var falseNext))
                        {
                            Traverse(falseNext, indentLevel + 1);
                        }
                        code.AppendLine($"{indent}}}");
                        break;

                    case "CheckColor":
                        int ccx = GetPropInt("X");
                        int ccy = GetPropInt("Y");
                        string hex = GetProp("HexColor", "#FFFFFF");

                        code.AppendLine($"{indent}if (CheckColor({ccx}, {ccy}, \"{hex}\"))");
                        code.AppendLine($"{indent}{{");
                        if (outEdges.TryGetValue(node.Id, out var ccOut) && ccOut.TryGetValue("True", out var ccTrueNext))
                        {
                            Traverse(ccTrueNext, indentLevel + 1);
                        }
                        code.AppendLine($"{indent}}}");
                        code.AppendLine($"{indent}else");
                        code.AppendLine($"{indent}{{");
                        if (outEdges.TryGetValue(node.Id, out var ccOut2) && ccOut2.TryGetValue("False", out var ccFalseNext))
                        {
                            Traverse(ccFalseNext, indentLevel + 1);
                        }
                        code.AppendLine($"{indent}}}");
                        break;

                    case "KeyPress":
                        string action = GetProp("ActionType", "KeyPress");
                        string keyOrText = GetProp("KeyOrText", "Enter");

                        if (action.Equals("TypeText", StringComparison.OrdinalIgnoreCase))
                        {
                            code.AppendLine($"{indent}TypeText(\"{EscapeString(keyOrText)}\");");
                        }
                        else
                        {
                            code.AppendLine($"{indent}KeyPress(\"{EscapeString(keyOrText)}\");");
                        }

                        if (outEdges.TryGetValue(node.Id, out var kpOut) && kpOut.TryGetValue("Next", out var kpNext))
                        {
                            Traverse(kpNext, indentLevel);
                        }
                        break;

                    case "Code":
                        string codeContent = GetProp("CodeContent", "");
                        code.AppendLine($"{indent}{codeContent}");
                        if (outEdges.TryGetValue(node.Id, out var codeOut) && codeOut.TryGetValue("Next", out var codeNext))
                        {
                            Traverse(codeNext, indentLevel);
                        }
                        break;

                    case "If":
                        string condition = GetProp("Condition", "true");
                        code.AppendLine($"{indent}if ({condition})");
                        code.AppendLine($"{indent}{{");
                        if (outEdges.TryGetValue(node.Id, out var ifOut) && ifOut.TryGetValue("True", out var ifTrueNext))
                        {
                            Traverse(ifTrueNext, indentLevel + 1);
                        }
                        code.AppendLine($"{indent}}}");  // close if block
                        code.AppendLine($"{indent}else");  // else keyword
                        code.AppendLine($"{indent}{{");  // open else block
                        if (outEdges.TryGetValue(node.Id, out var elseOut) && elseOut.TryGetValue("False", out var elseFalseNext))
                        {
                            Traverse(elseFalseNext, indentLevel + 1);
                        }
                        code.AppendLine($"{indent}}}");  // close else block
                        break;

    
                    case "SetVariable":

            string varName = GetProp("VariableName", "count");
            string varValue = GetProp("ValueExpression", "0");
            code.AppendLine(indent + "SetVar(\"" + varName + "\", " + varValue + ");");
            if (outEdges.TryGetValue(node.Id, out var setOut) && setOut.TryGetValue("Next", out var setNext))
            {
                Traverse(setNext, indentLevel);
            }
            break;

                    case "Loop":
                        int count = GetPropInt("Count", 5);
                        string loopVar = $"i_{++_loopCounter}";

                        if (count <= 0)
                        {
                            // Бесконечный цикл: выполняется до остановки скрипта (отмены через CancellationToken).
                            code.AppendLine($"{indent}while (true)");
                            code.AppendLine($"{indent}{{");
                            code.AppendLine($"{indent}    Token.ThrowIfCancellationRequested();");
                            if (outEdges.TryGetValue(node.Id, out var loopOut) && loopOut.TryGetValue("Body", out var bodyNext))
                            {
                                Traverse(bodyNext, indentLevel + 1);
                            }
                            code.AppendLine($"{indent}}}");
                            if (outEdges.TryGetValue(node.Id, out var loopOut2) && loopOut2.TryGetValue("Completed", out var completedNext))
                            {
                                Traverse(completedNext, indentLevel);
                            }
                        }
                        else
                        {
                            code.AppendLine($"{indent}int {loopVar} = 0;");
                            code.AppendLine($"{indent}for (int {loopVar} = 0; {loopVar} < {count}; {loopVar}++)");
                            code.AppendLine($"{indent}{{");
                            code.AppendLine($"{indent}    Token.ThrowIfCancellationRequested();");
                            if (outEdges.TryGetValue(node.Id, out var loopBodyOut) && loopBodyOut.TryGetValue("Body", out var bodyNext))
                            {
                                Traverse(bodyNext, indentLevel + 1);
                            }
                            code.AppendLine($"{indent}}}");
                            if (outEdges.TryGetValue(node.Id, out var loopCompletedOut) && loopCompletedOut.TryGetValue("Completed", out var completedNext))
                            {
                                Traverse(completedNext, indentLevel);
                            }
                        }
                        break;

                    case "Call":
                        string targetFunc = GetProp("TargetFunctionName", "");
                        string callName = SanitizeFunctionName(targetFunc);
                        if (!string.IsNullOrEmpty(callName))
                            code.AppendLine($"{indent}CallSub_{callName}();");
                        if (outEdges.TryGetValue(node.Id, out var callOut) && callOut.TryGetValue("Next", out var callNext))
                        {
                            Traverse(callNext, indentLevel);
                        }
                        break;
                }

                recursionStack.Remove(currentNodeId);
            }

            Traverse(startNode.Id, 0);

            if (subFunctions != null)
            {
                foreach (var sub in subFunctions)
                {
                    if (string.Equals(sub.Name, "Main", StringComparison.OrdinalIgnoreCase))
                        continue;

                    string funcName = SanitizeFunctionName(sub.Name);
                    if (string.IsNullOrEmpty(funcName))
                        funcName = "Sub";

                    code.AppendLine();
                    code.AppendLine($"void CallSub_{funcName}()");
                    code.AppendLine("{");
                    TranslateSubGraph(code, sub, 1);
                    code.AppendLine("}");
                }
            }

            code.AppendLine("Log(\"Graph script finished.\");");
            return code.ToString();
        }

        private static string EscapeString(string s)
        {
            if (string.IsNullOrEmpty(s))
                return string.Empty;
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"");
        }

        private static void TranslateSubGraph(StringBuilder code, (string Name, List<GraphNode> Nodes, List<GraphConnection> Connections) sub, int indentLevel)
        {
            if (sub.Nodes == null || sub.Nodes.Count == 0) { code.AppendLine("    // Empty sub-graph"); return; }
            var subNodeMap = sub.Nodes.ToDictionary(n => n.Id, n => n);
            var subStart = sub.Nodes.FirstOrDefault(n => n.Type == "Start");
            if (subStart == null) return;
            var subOutEdges = new Dictionary<string, Dictionary<string, string>>();
            foreach (var conn in sub.Connections ?? new List<GraphConnection>())
            {
                if (!subOutEdges.ContainsKey(conn.SourceNodeId)) subOutEdges[conn.SourceNodeId] = new Dictionary<string, string>();
                subOutEdges[conn.SourceNodeId][conn.SourcePort] = conn.TargetNodeId;
            }
            var subVisited = new HashSet<string>();
            var subRecursion = new HashSet<string>();
            int subLabelCounter = 1;
            var subLabels = new Dictionary<string, string>();
            void TraverseSub(string currentNodeId, int level)
            {
                if (string.IsNullOrEmpty(currentNodeId) || !subNodeMap.ContainsKey(currentNodeId)) return;
                string indent = new string(' ', level * 4);
                var node = subNodeMap[currentNodeId];
                if (subRecursion.Contains(currentNodeId))
                {
                    if (!subLabels.ContainsKey(currentNodeId)) subLabels[currentNodeId] = $"Label_{subLabelCounter++}";
                    code.AppendLine($"{indent}goto {subLabels[currentNodeId]};");
                    return;
                }
                if (subLabels.TryGetValue(currentNodeId, out string label))
                {
                    if (subVisited.Contains(currentNodeId)) { code.AppendLine($"{indent}goto {label};"); return; }
                    code.AppendLine($"{indent}{label}:");
                }
                subRecursion.Add(currentNodeId);
                subVisited.Add(currentNodeId);
                string GetSubProp(string key, string defaultValue = "")
                {
                    if (node.Properties.TryGetValue(key, out var val) && val != null) return val.ToString();
                    return defaultValue;
                }
                switch (node.Type)
                {
                    case "Start":
                        if (subOutEdges.TryGetValue(node.Id, out var sOut) && sOut.TryGetValue("Next", out var sNext)) TraverseSub(sNext, level);
                        break;
                    case "Click":
                        int scx = 0, scy = 0;
                        if (node.Properties.TryGetValue("X", out var vx) && vx is int ix) scx = ix;
                        else if (node.Properties.TryGetValue("X", out var vx2) && int.TryParse(vx2.ToString(), out int px)) scx = px;
                        if (node.Properties.TryGetValue("Y", out var vy) && vy is int iy) scy = iy;
                        else if (node.Properties.TryGetValue("Y", out var vy2) && int.TryParse(vy2.ToString(), out int py)) scy = py;
                        string sbtn = GetSubProp("Button", "Left");
                        if (sbtn.Equals("Right", StringComparison.OrdinalIgnoreCase)) code.AppendLine($"{indent}RightClick({scx}, {scy});");
                        else code.AppendLine($"{indent}Click({scx}, {scy});");
                        if (subOutEdges.TryGetValue(node.Id, out var sOut2) && sOut2.TryGetValue("Next", out var sNext2)) TraverseSub(sNext2, level);
                        break;
                    case "Sleep":
                        int sms = 1000;
                        if (node.Properties.TryGetValue("Milliseconds", out var vm) && vm is int im) sms = im;
                        else if (node.Properties.TryGetValue("Milliseconds", out var vm2) && int.TryParse(vm2.ToString(), out int pm)) sms = pm;
                        code.AppendLine($"{indent}Sleep({sms});");
                        if (subOutEdges.TryGetValue(node.Id, out var sOut3) && sOut3.TryGetValue("Next", out var sNext3)) TraverseSub(sNext3, level);
                        break;
                    case "Log":
                        string smsg = GetSubProp("Message", "Log message");
                        code.AppendLine($"{indent}Log(\"{EscapeString(smsg)}\");");
                        if (subOutEdges.TryGetValue(node.Id, out var sOut4) && sOut4.TryGetValue("Next", out var sNext4)) TraverseSub(sNext4, level);
                        break;
                    case "Call":
                        string scallTarget = GetSubProp("TargetFunctionName", "");
                        string scallName = SanitizeFunctionName(scallTarget);
                        if (!string.IsNullOrEmpty(scallName)) code.AppendLine($"{indent}CallSub_{scallName}();");
                        if (subOutEdges.TryGetValue(node.Id, out var sOut5) && sOut5.TryGetValue("Next", out var sNext5)) TraverseSub(sNext5, level);
                        break;
                    default: break;
                }
                subRecursion.Remove(currentNodeId);
            }
            TraverseSub(subStart.Id, indentLevel);
        }

        private static string SanitizeFunctionName(string name)
        {
            if (string.IsNullOrEmpty(name)) return string.Empty;
            return new string(name.Select(ch => char.IsLetterOrDigit(ch) || ch == '_' ? ch : '_').ToArray());
        }
    }


    }
}
