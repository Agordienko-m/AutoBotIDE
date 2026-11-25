            if (!_vm.Connections.Any(c => c.Source == outConn && c.Target == inConn))
                _vm.Connections.Add(new ConnectionViewModel(outConn, inConn));
            
            UpdateAllConnectorAnchors();

        }