using System;
using System.IO;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using AutoBot.Engine;
using System.Windows.Input;
using System.Text.Json;


namespace AutoBot.Studio
{
    public class RelayCommand : ICommand
    {
        private readonly Action<object> _execute;
        private readonly Func<object, bool> _canExecute;

        public RelayCommand(Action<object> execute, Func<object, bool> canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        public event EventHandler CanExecuteChanged
        {
            add => CommandManager.RequerySuggested += value;
            remove => CommandManager.RequerySuggested -= value;
        }

        public bool CanExecute(object parameter) => _canExecute == null || _canExecute(parameter);
        public void Execute(object parameter) => _execute(parameter);
    }

    public class ConnectorViewModel : INotifyPropertyChanged
    {
        private Point _anchor;
        public string Name { get; set; }
        public bool IsInput { get; set; }
        public NodeViewModel ParentNode { get; set; }
        public Point Anchor
        {
            get => _anchor;
            set { _anchor = value; OnPropertyChanged(); }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public abstract class NodeViewModel : INotifyPropertyChanged
    {
        private double _canvasX;
        private double _canvasY;
        private string _title;
        private double _actualWidth = 200;
        private double _actualHeight = 100;

        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string TypeName { get; protected set; }

        public string Title
        {
            get => _title;
            set { _title = value; OnPropertyChanged(); }
        }

        public double CanvasX
        {
            get => _canvasX;
            set { _canvasX = value; OnPropertyChanged(); }
        }

        public double CanvasY
        {
            get => _canvasY;
            set { _canvasY = value; OnPropertyChanged(); }
        }

        public double ActualWidth
        {
            get => _actualWidth;
            set { _actualWidth = value; OnPropertyChanged(); }
        }

        public double ActualHeight
        {
            get => _actualHeight;
            set { _actualHeight = value; OnPropertyChanged(); }
        }

        public ObservableCollection<ConnectorViewModel> Inputs { get; set; } = new();
        public ObservableCollection<ConnectorViewModel> Outputs { get; set; } = new();

        protected void InitializeConnectors()
        {
            foreach (var input in Inputs)
                input.ParentNode = this;
            foreach (var output in Outputs)
                output.ParentNode = this;
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public class StartNodeViewModel : NodeViewModel
    {
        public StartNodeViewModel()
        {
            TypeName = "Start";
            Title = "Старт (Start)";
            Outputs.Add(new ConnectorViewModel { Name = "Next", IsInput = false });
            InitializeConnectors();
        }
    }

    public class ClickNodeViewModel : NodeViewModel
    {
        private int _x = 100;
        private int _y = 100;
        private string _button = "Left";

        public int X
        {
            get => _x;
            set { _x = value; OnPropertyChanged(); }
        }
        public int Y
        {
            get => _y;
            set { _y = value; OnPropertyChanged(); }
        }
        public string Button
        {
            get => _button;
            set { _button = value; OnPropertyChanged(); }
        }

        public ClickNodeViewModel()
        {
            TypeName = "Click";
            Title = "Клик (Click)";
            Inputs.Add(new ConnectorViewModel { Name = "In", IsInput = true });
            Outputs.Add(new ConnectorViewModel { Name = "Next", IsInput = false });
            InitializeConnectors();
        }
    }

    public class SleepNodeViewModel : NodeViewModel
    {
        private int _milliseconds = 1000;

        public int Milliseconds
        {
            get => _milliseconds;
            set { _milliseconds = value; OnPropertyChanged(); }
        }

        public SleepNodeViewModel()
        {
            TypeName = "Sleep";
            Title = "Пауза (Sleep)";
            Inputs.Add(new ConnectorViewModel { Name = "In", IsInput = true });
            Outputs.Add(new ConnectorViewModel { Name = "Next", IsInput = false });
            InitializeConnectors();
        }
    }

    public class FindImageNodeViewModel : NodeViewModel
    {
        private string _templatePath = "Templates/button.png";
        private double _threshold = 0.85;
        private bool _clickIfFound = true;

        public string TemplatePath
        {
            get => _templatePath;
            set { _templatePath = value; OnPropertyChanged(); }
        }

        public double Threshold
        {
            get => _threshold;
            set { _threshold = value; OnPropertyChanged(); }
        }

        public bool ClickIfFound
        {
            get => _clickIfFound;
            set { _clickIfFound = value; OnPropertyChanged(); }
        }

        public FindImageNodeViewModel()
        {
            TypeName = "FindImage";
            Title = "Поиск картинки (FindImage)";
            Inputs.Add(new ConnectorViewModel { Name = "In", IsInput = true });
            Outputs.Add(new ConnectorViewModel { Name = "True", IsInput = false });
            Outputs.Add(new ConnectorViewModel { Name = "False", IsInput = false });
            InitializeConnectors();
        }
    }

    public class CheckColorNodeViewModel : NodeViewModel
    {
        private int _x = 100;
        private int _y = 100;
        private string _hexColor = "#FFFFFF";

        public int X
        {
            get => _x;
            set { _x = value; OnPropertyChanged(); }
        }
        public int Y
        {
            get => _y;
            set { _y = value; OnPropertyChanged(); }
        }
        public string HexColor
        {
            get => _hexColor;
            set { _hexColor = value; OnPropertyChanged(); }
        }

        public CheckColorNodeViewModel()
        {
            TypeName = "CheckColor";
            Title = "Проверка цвета (CheckColor)";
            Inputs.Add(new ConnectorViewModel { Name = "In", IsInput = true });
            Outputs.Add(new ConnectorViewModel { Name = "True", IsInput = false });
            Outputs.Add(new ConnectorViewModel { Name = "False", IsInput = false });
            InitializeConnectors();
        }
    }

    public class LogNodeViewModel : NodeViewModel
    {
        private string _message = "Hello AutoBot";

        public string Message
        {
            get => _message;
            set { _message = value; OnPropertyChanged(); }
        }

        public LogNodeViewModel()
        {
            TypeName = "Log";
            Title = "Лог / Сообщение (Log)";
            Inputs.Add(new ConnectorViewModel { Name = "In", IsInput = true });
            Outputs.Add(new ConnectorViewModel { Name = "Next", IsInput = false });
            InitializeConnectors();
        }
    }

    public class KeyPressNodeViewModel : NodeViewModel
    {
        private string _actionType = "KeyPress";
        private string _keyOrText = "Enter";

        public string ActionType
        {
            get => _actionType;
            set { _actionType = value; OnPropertyChanged(); }
        }

        public string KeyOrText
        {
            get => _keyOrText;
            set { _keyOrText = value; OnPropertyChanged(); }
        }

        public KeyPressNodeViewModel()
        {
            TypeName = "KeyPress";
            Title = "Клавиатура (Key)";
            Inputs.Add(new ConnectorViewModel { Name = "In", IsInput = true });
            Outputs.Add(new ConnectorViewModel { Name = "Next", IsInput = false });
            InitializeConnectors();
        }
    }

    public class LoopNodeViewModel : NodeViewModel
    {
        private int _count = 5;

        public int Count
        {
            get => _count;
            set { _count = value; OnPropertyChanged(); }
        }

        public LoopNodeViewModel()
        {
            TypeName = "Loop";
            Title = "Цикл (Loop)";
            Inputs.Add(new ConnectorViewModel { Name = "In", IsInput = true });
            Outputs.Add(new ConnectorViewModel { Name = "Body", IsInput = false });
            Outputs.Add(new ConnectorViewModel { Name = "Completed", IsInput = false });
            InitializeConnectors();
        }
    }

    public class CodeNodeViewModel : NodeViewModel
    {
        private string _codeContent = "// Напишите C# код\nLog(\"Выполнен блок кода\");";

        public string CodeContent
        {
            get => _codeContent;
            set { _codeContent = value; OnPropertyChanged(); }
        }

        public CodeNodeViewModel()
        {
            TypeName = "Code";
            Title = "Свой код (Code)";
            Inputs.Add(new ConnectorViewModel { Name = "In", IsInput = true });
            Outputs.Add(new ConnectorViewModel { Name = "Next", IsInput = false });
            InitializeConnectors();
        }
    }

    public class IfNodeViewModel : NodeViewModel
    {
        private string _condition = "true";

        public string Condition
        {
            get => _condition;
            set { _condition = value; OnPropertyChanged(); }
        }

        public IfNodeViewModel()
        {
            TypeName = "If";
            Title = "Условие (If)";
            Inputs.Add(new ConnectorViewModel { Name = "In", IsInput = true });
            Outputs.Add(new ConnectorViewModel { Name = "True", IsInput = false });
            Outputs.Add(new ConnectorViewModel { Name = "False", IsInput = false });
            InitializeConnectors();
        }
    }

    public class SetVariableNodeViewModel : NodeViewModel
    {
        private string _variableName = "count";
        private string _valueExpression = "0";

        public string VariableName
        {
            get => _variableName;
            set { _variableName = value; OnPropertyChanged(); }
        }

        public string ValueExpression
        {
            get => _valueExpression;
            set { _valueExpression = value; OnPropertyChanged(); }
        }

        public SetVariableNodeViewModel()
        {
            TypeName = "SetVariable";
            Title = "Переменная (SetVariable)";
            Inputs.Add(new ConnectorViewModel { Name = "In", IsInput = true });
            Outputs.Add(new ConnectorViewModel { Name = "Next", IsInput = false });
            InitializeConnectors();
        }
    }

    public class ConnectionViewModel : INotifyPropertyChanged
    {
        private ConnectorViewModel _source;
        private ConnectorViewModel _target;

        public ConnectionViewModel()
        {
        }

        public ConnectionViewModel(ConnectorViewModel source, ConnectorViewModel target)
        {
            Source = source;
            Target = target;
        }

        public ConnectorViewModel Source
        {
            get => _source;
            set
            {
                if (_source != value)
                {
                    if (_source != null)
                        _source.PropertyChanged -= OnConnectorPropertyChanged;
                    _source = value;
                    if (_source != null)
                        _source.PropertyChanged += OnConnectorPropertyChanged;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(SourcePoint));
                    OnPropertyChanged(nameof(TargetPoint));
                    OnPropertyChanged(nameof(CurveGeometry));
                }
            }
        }

        public ConnectorViewModel Target
        {
            get => _target;
            set
            {
                if (_target != value)
                {
                    if (_target != null)
                        _target.PropertyChanged -= OnConnectorPropertyChanged;
                    _target = value;
                    if (_target != null)
                        _target.PropertyChanged += OnConnectorPropertyChanged;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(TargetPoint));
                    OnPropertyChanged(nameof(SourcePoint));
                    OnPropertyChanged(nameof(CurveGeometry));
                }
            }
        }

        private void OnConnectorPropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(ConnectorViewModel.Anchor))
            {
                OnPropertyChanged(nameof(SourcePoint));
                OnPropertyChanged(nameof(TargetPoint));
                OnPropertyChanged(nameof(CurveGeometry));
            }
        }

        public Point SourcePoint
        {
            get
            {
                if (_source == null) return new Point(0, 0);
                return _source.Anchor;
            }
        }

        public Point TargetPoint
        {
            get
            {
                if (_target == null) return new Point(0, 0);
                return _target.Anchor;
            }
        }

        public PathGeometry CurveGeometry
        {
            get
            {
                var s = SourcePoint;
                var t = TargetPoint;
                double controlX1 = s.X + Math.Max(50, Math.Abs(t.X - s.X) * 0.5);
                double controlX2 = t.X - Math.Max(50, Math.Abs(t.X - s.X) * 0.5);

                var figure = new PathFigure
                {
                    StartPoint = s,
                    IsClosed = false,
                    IsFilled = false
                };
                figure.Segments.Add(new BezierSegment
                {
                    Point1 = new Point(controlX1, s.Y),
                    Point2 = new Point(controlX2, t.Y),
                    Point3 = t,
                    IsStroked = true
                });

                var geometry = new PathGeometry
                {
                    Figures = { figure }
                };
                geometry.Freeze();
                return geometry;
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public class NodeDto
    {
        public string Id { get; set; } = "";
        public string TypeName { get; set; } = "";
        public double CanvasX { get; set; }
        public double CanvasY { get; set; }

        public int? X { get; set; }
        public int? Y { get; set; }
        public string? Button { get; set; }
        public int? Milliseconds { get; set; }
        public string? TemplatePath { get; set; }
        public double? Threshold { get; set; }
        public bool? ClickIfFound { get; set; }
        public string? HexColor { get; set; }
        public int? Count { get; set; }
        public string? Message { get; set; }
        public string? ActionType { get; set; }
        public string? KeyOrText { get; set; }
        public string? CodeContent { get; set; }
        public string? Condition { get; set; }
        public string? VariableName { get; set; }
        public string? ValueExpression { get; set; }
    }

    public class ConnectionDto
    {
        public string SourceNodeId { get; set; } = "";
        public string SourcePort { get; set; } = "";
        public string TargetNodeId { get; set; } = "";
        public string TargetPort { get; set; } = "";
    }

    public class GraphProjectDto
    {
        public List<NodeDto> Nodes { get; set; } = new();
        public List<ConnectionDto> Connections { get; set; } = new();
        public string CodeText { get; set; } = "";
    }

    public class GraphEditorViewModel : INotifyPropertyChanged
    {
        public ObservableCollection<NodeViewModel> Nodes { get; } = new();
        public ObservableCollection<ConnectionViewModel> Connections { get; } = new();

        public ICommand AddStartCommand { get; }
        public ICommand AddClickCommand { get; }
        public ICommand AddSleepCommand { get; }
        public ICommand AddFindImageCommand { get; }
        public ICommand AddCheckColorCommand { get; }
        public ICommand AddLogCommand { get; }
        public ICommand AddKeyPressCommand { get; }
        public ICommand AddLoopCommand { get; }
        public ICommand AddCodeCommand { get; }
        public ICommand AddIfCommand { get; }

        public ICommand AddSetVariableCommand { get; }

        public GraphEditorViewModel()
        {
            Nodes.Add(new StartNodeViewModel { CanvasX = 100, CanvasY = 100 });

            AddStartCommand = new RelayCommand(_ =>
            {
                int count = Nodes.Count;
                Nodes.Add(new StartNodeViewModel { CanvasX = 150 + (count % 5) * 40, CanvasY = 150 + (count / 5) * 40 });
            });

            AddClickCommand = new RelayCommand(_ =>
            {
                int count = Nodes.Count;
                Nodes.Add(new ClickNodeViewModel { CanvasX = 150 + (count % 5) * 40, CanvasY = 150 + (count / 5) * 40 });
            });

            AddSleepCommand = new RelayCommand(_ =>
            {
                int count = Nodes.Count;
                Nodes.Add(new SleepNodeViewModel { CanvasX = 150 + (count % 5) * 40, CanvasY = 150 + (count / 5) * 40 });
            });

            AddFindImageCommand = new RelayCommand(_ =>
            {
                int count = Nodes.Count;
                Nodes.Add(new FindImageNodeViewModel { CanvasX = 150 + (count % 5) * 40, CanvasY = 150 + (count / 5) * 40 });
            });

            AddCheckColorCommand = new RelayCommand(_ =>
            {
                int count = Nodes.Count;
                Nodes.Add(new CheckColorNodeViewModel { CanvasX = 150 + (count % 5) * 40, CanvasY = 150 + (count / 5) * 40 });
            });

            AddLogCommand = new RelayCommand(_ =>
            {
                int count = Nodes.Count;
                Nodes.Add(new LogNodeViewModel { CanvasX = 150 + (count % 5) * 40, CanvasY = 150 + (count / 5) * 40 });
            });

            AddKeyPressCommand = new RelayCommand(_ =>
            {
                int count = Nodes.Count;
                Nodes.Add(new KeyPressNodeViewModel { CanvasX = 150 + (count % 5) * 40, CanvasY = 150 + (count / 5) * 40 });
            });

            AddLoopCommand = new RelayCommand(_ =>
            {
                int count = Nodes.Count;
                Nodes.Add(new LoopNodeViewModel { CanvasX = 150 + (count % 5) * 40, CanvasY = 150 + (count / 5) * 40 });
            });
            AddCodeCommand = new RelayCommand(_ =>
            {
                int count2 = Nodes.Count;
                Nodes.Add(new CodeNodeViewModel { CanvasX = 150 + (count2 % 5) * 40, CanvasY = 150 + (count2 / 5) * 40 });
            });

            AddIfCommand = new RelayCommand(_ =>
            {
                int count3 = Nodes.Count;
                Nodes.Add(new IfNodeViewModel { CanvasX = 150 + (count3 % 5) * 40, CanvasY = 150 + (count3 / 5) * 40 });
            });

            AddSetVariableCommand = new RelayCommand(_ =>
            {
                int count4 = Nodes.Count;
                Nodes.Add(new SetVariableNodeViewModel { CanvasX = 150 + (count4 % 5) * 40, CanvasY = 150 + (count4 / 5) * 40 });
            });
        }

        public string TranslateToCSharp()
        {
            var engineNodes = new List<ScriptEngine.GraphNode>();

            foreach (var vm in Nodes)
            {
                var enode = new ScriptEngine.GraphNode
                {
                    Id = vm.Id,
                    Type = vm.TypeName,
                    Properties = new Dictionary<string, object>()
                };

                if (vm is ClickNodeViewModel c)
                {
                    enode.Properties["X"] = c.X;
                    enode.Properties["Y"] = c.Y;
                    enode.Properties["Button"] = c.Button;
                }
                else if (vm is SleepNodeViewModel s)
                {
                    enode.Properties["Milliseconds"] = s.Milliseconds;
                }
                else if (vm is FindImageNodeViewModel f)
                {
                    enode.Properties["TemplatePath"] = f.TemplatePath;
                    enode.Properties["Threshold"] = f.Threshold;
                    enode.Properties["ClickIfFound"] = f.ClickIfFound;
                }
                else if (vm is CheckColorNodeViewModel cc)
                {
                    enode.Properties["X"] = cc.X;
                    enode.Properties["Y"] = cc.Y;
                    enode.Properties["HexColor"] = cc.HexColor;
                }
                else if (vm is LogNodeViewModel l)
                {
                    enode.Properties["Message"] = l.Message;
                }
                else if (vm is LoopNodeViewModel lp)
                {
                    enode.Properties["Count"] = lp.Count;
                }
                else if (vm is KeyPressNodeViewModel kp)
                {
                    enode.Properties["ActionType"] = kp.ActionType;
                    enode.Properties["KeyOrText"] = kp.KeyOrText;
                }
                else if (vm is CodeNodeViewModel cn)
                {
                    enode.Properties["CodeContent"] = cn.CodeContent;
                }
                else if (vm is SetVariableNodeViewModel svm)
                {
                    enode.Properties["VariableName"] = svm.VariableName;
                    enode.Properties["ValueExpression"] = svm.ValueExpression;
                }
                else if (vm is IfNodeViewModel ifn)
                {
                    enode.Properties["Condition"] = ifn.Condition;
                }

                engineNodes.Add(enode);
            }

            var engineConnections = new List<ScriptEngine.GraphConnection>();
            foreach (var conn in Connections)
            {
                if (conn.Source == null || conn.Target == null) continue;

                string sourceNodeId = null;
                string sourcePort = conn.Source.Name;

                foreach (var vm in Nodes)
                {
                    if (vm.Outputs.Contains(conn.Source))
                    {
                        sourceNodeId = vm.Id;
                        break;
                    }
                }

                string targetNodeId = null;
                string targetPort = conn.Target.Name;

                foreach (var vm in Nodes)
                {
                    if (vm.Inputs.Contains(conn.Target))
                    {
                        targetNodeId = vm.Id;
                        break;
                    }
                }

                if (!string.IsNullOrEmpty(sourceNodeId) && !string.IsNullOrEmpty(targetNodeId))
                {
                    engineConnections.Add(new ScriptEngine.GraphConnection
                    {
                        SourceNodeId = sourceNodeId,
                        SourcePort = sourcePort,
                        TargetNodeId = targetNodeId,
                        TargetPort = targetPort
                    });
                }
            }

            return ScriptEngine.TranslateGraph(engineNodes, engineConnections);
        }

        public void SaveToFile(string filePath, string codeText)
        {
            var dto = new GraphProjectDto
            {
                CodeText = codeText,
                Nodes = new List<NodeDto>(),
                Connections = new List<ConnectionDto>()
            };

            foreach (var node in Nodes)
            {
                var ndto = new NodeDto
                {
                    Id = node.Id,
                    TypeName = node.TypeName,
                    CanvasX = node.CanvasX,
                    CanvasY = node.CanvasY
                };

                switch (node)
                {
                    case ClickNodeViewModel c:
                        ndto.X = c.X;
                        ndto.Y = c.Y;
                        ndto.Button = c.Button;
                        break;
                    case SleepNodeViewModel s:
                        ndto.Milliseconds = s.Milliseconds;
                        break;
                    case FindImageNodeViewModel f:
                        ndto.TemplatePath = f.TemplatePath;
                        ndto.Threshold = f.Threshold;
                        ndto.ClickIfFound = f.ClickIfFound;
                        break;
                    case CheckColorNodeViewModel cc:
                        ndto.X = cc.X;
                        ndto.Y = cc.Y;
                        ndto.HexColor = cc.HexColor;
                        break;
                    case LogNodeViewModel l:
                        ndto.Message = l.Message;
                        break;
                    case LoopNodeViewModel lp:
                        ndto.Count = lp.Count;
                        break;
                    case KeyPressNodeViewModel kp:
                        ndto.ActionType = kp.ActionType;
                        ndto.KeyOrText = kp.KeyOrText;
                        break;
                    case CodeNodeViewModel cn:
                        ndto.CodeContent = cn.CodeContent;
                        break;
                    case IfNodeViewModel ifn:
                        ndto.Condition = ifn.Condition;
                        break;
                    case SetVariableNodeViewModel svm:
                        ndto.VariableName = svm.VariableName;
                        ndto.ValueExpression = svm.ValueExpression;
                        break;
                }

                dto.Nodes.Add(ndto);
            }

            foreach (var conn in Connections)
            {
                if (conn.Source == null || conn.Target == null) continue;

                string sourceNodeId = "";
                foreach (var vm in Nodes)
                {
                    if (vm.Outputs.Contains(conn.Source))
                    {
                        sourceNodeId = vm.Id;
                        break;
                    }
                }

                string targetNodeId = "";
                foreach (var vm in Nodes)
                {
                    if (vm.Inputs.Contains(conn.Target))
                    {
                        targetNodeId = vm.Id;
                        break;
                    }
                }

                if (!string.IsNullOrEmpty(sourceNodeId) && !string.IsNullOrEmpty(targetNodeId))
                {
                    dto.Connections.Add(new ConnectionDto
                    {
                        SourceNodeId = sourceNodeId,
                        SourcePort = conn.Source.Name,
                        TargetNodeId = targetNodeId,
                        TargetPort = conn.Target.Name
                    });
                }
            }

            var options = new JsonSerializerOptions { WriteIndented = true };
            File.WriteAllText(filePath, JsonSerializer.Serialize(dto, options));
        }

        public string LoadFromFile(string filePath)
        {
            var json = File.ReadAllText(filePath);
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var dto = JsonSerializer.Deserialize<GraphProjectDto>(json, options);

            if (dto == null)
                return string.Empty;

            Connections.Clear();
            Nodes.Clear();

            foreach (var ndto in dto.Nodes)
            {
                NodeViewModel node = ndto.TypeName switch
                {
                    "Start" => new StartNodeViewModel(),
                    "Click" => new ClickNodeViewModel(),
                    "Sleep" => new SleepNodeViewModel(),
                    "FindImage" => new FindImageNodeViewModel(),
                    "CheckColor" => new CheckColorNodeViewModel(),
                    "Log" => new LogNodeViewModel(),
                    "Loop" => new LoopNodeViewModel(),
                    "Code" => new CodeNodeViewModel(),
                    "If" => new IfNodeViewModel(),
                    "SetVariable" => new SetVariableNodeViewModel(),
                    _ => null
                };

                if (node == null)
                    continue;

                node.Id = ndto.Id;
                node.CanvasX = ndto.CanvasX;
                node.CanvasY = ndto.CanvasY;

                switch (node)
                {
                    case ClickNodeViewModel c:
                        if (ndto.X.HasValue) c.X = ndto.X.Value;
                        if (ndto.Y.HasValue) c.Y = ndto.Y.Value;
                        if (ndto.Button != null) c.Button = ndto.Button;
                        break;
                    case SleepNodeViewModel s:
                        if (ndto.Milliseconds.HasValue) s.Milliseconds = ndto.Milliseconds.Value;
                        break;
                    case FindImageNodeViewModel f:
                        if (ndto.TemplatePath != null) f.TemplatePath = ndto.TemplatePath;
                        if (ndto.Threshold.HasValue) f.Threshold = ndto.Threshold.Value;
                        if (ndto.ClickIfFound.HasValue) f.ClickIfFound = ndto.ClickIfFound.Value;
                        break;
                    case CheckColorNodeViewModel cc:
                        if (ndto.X.HasValue) cc.X = ndto.X.Value;
                        if (ndto.Y.HasValue) cc.Y = ndto.Y.Value;
                        if (ndto.HexColor != null) cc.HexColor = ndto.HexColor;
                        break;
                    case LogNodeViewModel l:
                        if (ndto.Message != null) l.Message = ndto.Message;
                        break;
                    case LoopNodeViewModel lp:
                        if (ndto.Count.HasValue) lp.Count = ndto.Count.Value;
                        break;
                    case KeyPressNodeViewModel kp:
                        if (ndto.ActionType != null) kp.ActionType = ndto.ActionType;
                        if (ndto.KeyOrText != null) kp.KeyOrText = ndto.KeyOrText;
                        break;
                    case CodeNodeViewModel cn:
                        if (ndto.CodeContent != null) cn.CodeContent = ndto.CodeContent;
                        break;
                    case IfNodeViewModel ifn:
                        if (ndto.Condition != null) ifn.Condition = ndto.Condition;
                        break;
                    case SetVariableNodeViewModel svm:
                        if (ndto.VariableName != null) svm.VariableName = ndto.VariableName;
                        if (ndto.ValueExpression != null) svm.ValueExpression = ndto.ValueExpression;
                        break;
                }

                Nodes.Add(node);
            }

            foreach (var c in dto.Connections)
            {
                var sourceNode = Nodes.FirstOrDefault(n => n.Id == c.SourceNodeId);
                var targetNode = Nodes.FirstOrDefault(n => n.Id == c.TargetNodeId);
                if (sourceNode == null || targetNode == null)
                    continue;

                var sourceConnector = sourceNode.Outputs.FirstOrDefault(o => o.Name == c.SourcePort);
                var targetConnector = targetNode.Inputs.FirstOrDefault(i => i.Name == c.TargetPort);
                if (sourceConnector == null || targetConnector == null)
                    continue;

                Connections.Add(new ConnectionViewModel(sourceConnector, targetConnector));
            }

            return dto.CodeText ?? string.Empty;
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
