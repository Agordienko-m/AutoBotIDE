import re
path = r'c:\Projects\AutoBotIDE\AutoBot.Studio\MainWindow.xaml'
with open(path, 'r', encoding='utf-8') as f:
    content = f.read()

start = '<!-- Node Template for ClickNode -->'
end = '<!-- Node Template for SleepNode -->'
m = re.search(re.escape(start) + r'.*?', content, re.DOTALL)
if m:
    section = m.group(0)
    section = section.replace('\n                            <!-- Node Template for SleepNode -->', '')
    
    new_section = '''<!-- Node Template for ClickNode -->
                            <DataTemplate DataType="{x:Type local:ClickNodeViewModel}">
                                <Border Background="#1B3B2B" BorderBrush="#2E6B4E" BorderThickness="1" CornerRadius="4" Padding="4">
                                    <Grid>
                                        <Grid.RowDefinitions>
                                            <RowDefinition Height="Auto"/>
                                            <RowDefinition Height="*"/>
                                        </Grid.RowDefinitions>
                                        <Border Grid.Row="0" Background="#132A1E" CornerRadius="3,3,0,0" Padding="4,2">
                                            <TextBlock Text="{Binding Title}" Foreground="White" FontWeight="Bold"/>
                                        </Border>
                                        <nodify:Node Grid.Row="1" Header="{Binding Title}"
                                                      Input="{Binding Inputs}"
                                                      Output="{Binding Outputs}"
                                                      Background="Transparent"
                                                      BorderBrush="Transparent"
                                                      BorderThickness="0"
                                                      MinWidth="180">
                                            <StackPanel Margin="8">
                                                <Grid Margin="0,2">
                                                    <Grid.ColumnDefinitions>
                                                        <ColumnDefinition Width="30"/><ColumnDefinition Width="*"/>
                                                        <ColumnDefinition Width="30"/><ColumnDefinition Width="*"/>
                                                    </Grid.ColumnDefinitions>
                                                    <TextBlock Text="X:" VerticalAlignment="Center" Foreground="White"/>
                                                    <TextBox Grid.Column="1" Text="{Binding X, UpdateSourceTrigger=PropertyChanged}" Margin="2,0" Background="#2D2D30" Foreground="White" BorderBrush="#555555"/>
                                                    <TextBlock Grid.Column="2" Text="Y:" VerticalAlignment="Center" Margin="5,0,0,0" Foreground="White"/>
                                                    <TextBox Grid.Column="3" Text="{Binding Y, UpdateSourceTrigger=PropertyChanged}" Margin="2,0" Background="#2D2D30" Foreground="White" BorderBrush="#555555"/>
                                                </Grid>
                                                <StackPanel Orientation="Horizontal" Margin="0,5,0,0">
                                                    <TextBlock Text="Btn:" VerticalAlignment="Center" Margin="0,0,5,0" Foreground="White"/>
                                                    <ComboBox SelectedValue="{Binding Button}" Width="100">
                                                        <ComboBoxItem Content="Left"/>
                                                        <ComboBoxItem Content="Right"/>
                                                    </ComboBox>
                                                </StackPanel>
                                            </StackPanel>
                                        </nodify:Node>
                                        <Button Grid.Row="0" Grid.RowSpan="2" HorizontalAlignment="Right" VerticalAlignment="Top" Content="✕"
                                                Command="{Binding DataContext.RemoveNodeCommand, Source={x:Reference GraphEditor}}"
                                                CommandParameter="{Binding}"
                                                Background="Transparent" BorderBrush="Transparent" Foreground="White"
                                                Padding="2" Margin="-2,-2,0,0" FontWeight="Bold"/>
                                        <Border Grid.Row="0" Grid.RowSpan="2" ContextMenu="{StaticResource NodeContextMenu}" Background="Transparent" />
                                    </Grid>
                                </Border>
                            </DataTemplate>'''
    content = content.replace(section, new_section)
    with open(path, 'w', encoding='utf-8') as f:
        f.write(content)
    print("ClickNode fixed")
else:
    print("ClickNode section not found")