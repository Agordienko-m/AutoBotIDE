import re
path = r'c:\Projects\AutoBotIDE\AutoBot.Studio\MainWindow.xaml'
with open(path, 'r', encoding='utf-8') as f:
    content = f.read()

start = '<!-- Node Template for FindImageNode -->'
end = '<!-- Node Template for CheckColorNode -->'
m = re.search(re.escape(start) + r'.*?', content, re.DOTALL)
if m:
    section = m.group(0)
    section = section.replace('\n                            <!-- Node Template for CheckColorNode -->', '')
    
    new_section = '''<!-- Node Template for FindImageNode -->
                            <DataTemplate DataType="{x:Type local:FindImageNodeViewModel}">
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
                                                      MinWidth="220">
                                            <StackPanel Margin="8">
                                                <TextBlock Text="Template Path:" Margin="0,0,0,2" Foreground="White"/>
                                                <Grid>
                                                    <Grid.ColumnDefinitions>
                                                        <ColumnDefinition Width="*"/>
                                                        <ColumnDefinition Width="30"/>
                                                    </Grid.ColumnDefinitions>
                                                    <TextBox Text="{Binding TemplatePath, UpdateSourceTrigger=PropertyChanged}" VerticalAlignment="Center" Background="#2D2D30" Foreground="White" BorderBrush="#555555"/>
                                                    <Button Grid.Column="1" Content="..." Command="{Binding BrowseCommand}" Margin="2,0,0,0"/>
                                                </Grid>
                                                <TextBlock Text="Threshold (0-1):" Margin="0,5,0,2" Foreground="White"/>
                                                <TextBox Text="{Binding Threshold, UpdateSourceTrigger=PropertyChanged}" Background="#2D2D30" Foreground="White" BorderBrush="#555555"/>
                                                <CheckBox Content="Click if found" IsChecked="{Binding ClickIfFound}" Margin="0,5,0,0" Foreground="White"/>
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
    print("FindImageNode fixed")
else:
    print("FindImageNode section not found")