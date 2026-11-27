using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace AutoBot.Studio.Services
{
    public class GraphService
    {
        private readonly GraphEditorViewModel _vm;
        private readonly Canvas _canvas;
        private readonly ItemsControl _items;
        private readonly Dispatcher _dispatcher;

        private Ellipse? _src;
        private ConnectorViewModel? _srcConn;
        private Line? _temp;
        private Point _start;
        private NodeViewModel? _drag;
        private bool _dragging;

        /// <summary>
        /// Current zoom scale. Used to convert mouse deltas to logical coordinates.
        /// </summary>
        public double Scale { get; set; } = 1.0;

        public GraphService(GraphEditorViewModel vm, Canvas canvas, ItemsControl items, Dispatcher dispatcher)
        {
            _vm = vm;
            _canvas = canvas;
            _items = items;
            _dispatcher = dispatcher;

            _items.LayoutUpdated += (s, e) =>
            {
                _dispatcher.Invoke(() => UpdateAllConnectorAnchors());
            };
        }

        private Point GetConnectorCenter(FrameworkElement element)
        {
            return element.TransformToAncestor(_canvas).Transform(new Point(element.ActualWidth / 2, element.ActualHeight / 2));
        }

        public void NodeHeaderDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton != MouseButton.Left) return;
            if (e.OriginalSource is FrameworkElement fe && fe.Parent is Button) return;
            var border = sender as Border;
            var node = border?.DataContext as NodeViewModel;
            if (node == null) return;

            _drag = node;
            _start = e.GetPosition(_canvas);
            _dragging = true;
            border?.CaptureMouse();
            e.Handled = true;
        }

        public void UpdateAllConnectorAnchors()
        {
            UpdateAllConnectorAnchorsRecursive(_canvas);
        }

        private void UpdateAllConnectorAnchorsRecursive(DependencyObject parent)
        {
            int count = VisualTreeHelper.GetChildrenCount(parent);
            for (int i = 0; i < count; i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);

                if (child is Ellipse el && el.Tag is ConnectorViewModel c)
                {
                    if (el.IsLoaded && el.ActualWidth > 0 && el.ActualHeight > 0)
                    {
                        c.Anchor = el.TransformToAncestor(_canvas).Transform(
                            new Point(el.ActualWidth / 2, el.ActualHeight / 2));
                    }
                }

                UpdateAllConnectorAnchorsRecursive(child);
            }
        }

        public void ConnectorDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton != MouseButton.Left) return;
            var ellipse = sender as Ellipse;
            var connector = ellipse?.Tag as ConnectorViewModel;
            if (ellipse == null || connector == null) return;

            _src = ellipse;
            _srcConn = connector;
            _start = e.GetPosition(_canvas);

            var center = GetConnectorCenter(ellipse);
            _temp = new Line
            {
                Stroke = Brushes.Cyan,
                StrokeThickness = 2,
                StrokeDashArray = new DoubleCollection { 4, 2 },
                IsHitTestVisible = false,
                X1 = center.X,
                Y1 = center.Y,
                X2 = _start.X,
                Y2 = _start.Y
            };
            _canvas.Children.Add(_temp);
            ellipse.CaptureMouse();
            e.Handled = true;
        }

        public void MouseMove(object sender, MouseEventArgs e)
        {
            if (_dragging && _drag != null)
            {
                var pos = e.GetPosition(_canvas);
                var delta = pos - _start;
                // Divide by scale to maintain consistent dragging feel at different zoom levels
                _drag.CanvasX += delta.X / Scale;
                _drag.CanvasY += delta.Y / Scale;
                _start = pos;

                // Обновляем линии при движении блока
                foreach (var conn in _vm.Connections)
                {
                    if (conn.Source?.ParentNode == _drag || conn.Target?.ParentNode == _drag)
                    {
                        var s = conn.Source;
                        var t = conn.Target;
                        conn.Source = null;
                        conn.Source = s;
                        conn.Target = null;
                        conn.Target = t;
                    }
                }
                UpdateAllConnectorAnchors();

                return;
            }
            if (_temp != null && _src != null)
            {
                var pos = e.GetPosition(_canvas);
                _temp.X2 = pos.X;
                _temp.Y2 = pos.Y;
            }
        }

        public void MouseUp(object sender, MouseButtonEventArgs e)
        {
            if (_dragging)
            {
                _dragging = false;
                _drag = null;
                Mouse.Capture(null);
                e.Handled = true;
                return;
            }

            if (_temp != null)
            {
                _canvas.Children.Remove(_temp);
                _temp = null;
            }

            if (_srcConn != null)
            {
                var pos = e.GetPosition(_canvas);
                var targetEllipse = FindEllipseAt(pos);
                var tc = targetEllipse?.Tag as ConnectorViewModel;
                if (tc != null && tc.ParentNode != _srcConn.ParentNode)
                {
                    Complete(_srcConn, tc);
                }
            }

            Mouse.Capture(null);
            _src = null;
            _srcConn = null;
            e.Handled = true;
        }

        private Ellipse? FindEllipseAt(Point pt)
        {
            Ellipse? found = null;
            VisualTreeHelper.HitTest(_canvas, null, result =>
            {
                if (result.VisualHit is Ellipse el && el != _src && el.Tag is ConnectorViewModel)
                {
                    found = el;
                    return HitTestResultBehavior.Stop;
                }
                return HitTestResultBehavior.Continue;
            }, new PointHitTestParameters(pt));
            return found;
        }

        private void Complete(ConnectorViewModel s, ConnectorViewModel t)
        {
            var outConn = s;
            var inConn = t;
            if (outConn.IsInput && !inConn.IsInput)
            {
                var tmp = outConn;
                outConn = inConn;
                inConn = tmp;
            }
            if (outConn.IsInput || !inConn.IsInput || outConn == inConn) return;

            var old = _vm.Connections.FirstOrDefault(c => c.Source == outConn);
            if (old != null)
                _vm.Connections.Remove(old);

            if (!_vm.Connections.Any(c => c.Source == outConn && c.Target == inConn))
                _vm.Connections.Add(new ConnectionViewModel(outConn, inConn));
            
            UpdateAllConnectorAnchors();

        }

        public void DeleteNode(object sender, RoutedEventArgs e)
        {
            var btn = sender as Button;
            var node = btn?.DataContext as NodeViewModel;
            if (node == null || node is StartNodeViewModel) return;

            var conns = _vm.Connections.Where(c => node.Inputs.Contains(c.Target) || node.Outputs.Contains(c.Source)).ToList();
            foreach (var c in conns)
                _vm.Connections.Remove(c);

            _vm.Nodes.Remove(node);
        }

        public void DeleteConnection(object sender, RoutedEventArgs e)
        {
            ConnectionViewModel? conn = null;

            // Контекстное меню на линии: OriginalSource — MenuItem.
            // DataContext MenuItem заполняется через Path.Tag (см. MainWindow.xaml,
            // ContextMenu.DataContext = PlacementTarget.Tag).
            if (e.OriginalSource is MenuItem mi && mi.DataContext is ConnectionViewModel c)
                conn = c;
            // Прямой клик по кривой Bezie: OriginalSource — Path, его Tag — ConnectionViewModel.
            else if (e.OriginalSource is Path p && p.Tag is ConnectionViewModel c2)
                conn = c2;

            if (conn == null) return;

            // Очищаем привязки к портам Source/Target, чтобы после удаления связи
            // не оставались «висячие» ссылки на разъёмы узлов.
            conn.Source = null!;
            conn.Target = null!;

            // Удаляем именно из текущей активной коллекции (ActiveFunction.Connections).
            _vm.Connections.Remove(conn);
        }

        /// <summary>
        /// Gets all connections connected to a specific port (either as Source or Target).
        /// </summary>
        /// <param name="conn">The connector view model.</param>
        /// <returns>Collection of connection view models to remove.</returns>
        public List<ConnectionViewModel> GetConnectionsForPort(ConnectorViewModel conn)
        {
            var result = new List<ConnectionViewModel>();
            if (conn == null) return result;

            // Get all connections where this connector is Source or Target
            var conns = _vm.Connections.Where(c => c.Source == conn || c.Target == conn).ToList();
            result.AddRange(conns);
            return result;
        }

        public void MinimizeStudio(Window owner)
        {
            _dispatcher.Invoke(() =>
            {
                if (owner.WindowState != WindowState.Minimized)
                    owner.WindowState = WindowState.Minimized;
            });
        }

        public void RestoreStudio(Window owner)
        {
            _dispatcher.Invoke(() =>
            {
                if (owner.WindowState == WindowState.Minimized)
                {
                    owner.WindowState = WindowState.Normal;
                    owner.Activate();
                }
            });
        }
    }
}
