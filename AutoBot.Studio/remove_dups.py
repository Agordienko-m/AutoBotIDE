path = r'c:\Projects\AutoBotIDE\AutoBot.Studio\MainWindow.xaml'
with open(path, 'r', encoding='utf-8') as f:
    content = f.read()

import re

# Remove complete broken duplicate templates that have <Grid> on one line
pattern1 = r'\n                            <DataTemplate DataType="{x:Type local:ClickNodeViewModel}">\n                                <Border Background="#1B3B2B" BorderBrush="#2E6B4E" BorderThickness="1" CornerRadius="4" Padding="4"><Grid><Grid.RowDefinitions><RowDefinition Height="Auto"/><RowDefinition Height="\*"/></Grid.RowDefinitions><Border Grid.Row="0" Background="#132A1E" CornerRadius="3,3,0,0" Padding="4,2"><TextBlock Text="{Binding Title}" Foreground="White" FontWeight="Bold"/></Border><nodify:Node Grid.Row="1" Header="{Binding Title}"\n                                                      Input="{Binding Inputs}"\n                                                      Output="{Binding Outputs}"\n                                                      MinWidth="180" Background="Transparent" BorderBrush="Transparent" BorderThickness="0">\n                                     <StackPanel Margin="8">.*?</nodify:Node>\n                             </DataTemplate>'

content = re.sub(pattern1, '', content, flags=re.DOTALL)

pattern2 = r'\n                            <DataTemplate DataType="{x:Type local:SleepNodeViewModel}">\n                                <Border Background="#1B3B2B" BorderBrush="#2E6B4E" BorderThickness="1" CornerRadius="4" Padding="4"><Grid><Grid.RowDefinitions><RowDefinition Height="Auto"/><RowDefinition Height="\*"/></Grid.RowDefinitions><Border Grid.Row="0" Background="#132A1E" CornerRadius="3,3,0,0" Padding="4,2"><TextBlock Text="{Binding Title}" Foreground="White" FontWeight="Bold"/></Border><nodify:Node Grid.Row="1" Header="{Binding Title}"\n                                                      Input="{Binding Inputs}"\n                                                      Output="{Binding Outputs}"\n                                                      MinWidth="160" Background="Transparent" BorderBrush="Transparent" BorderThickness="0">\n                                     <StackPanel Margin="8">.*?</nodify:Node>\n                             </DataTemplate>'

content = re.sub(pattern2, '', content, flags=re.DOTALL)

pattern3 = r'\n                            <DataTemplate DataType="{x:Type local:FindImageNodeViewModel}">\n                                <Border Background="#1B3B2B" BorderBrush="#2E6B4E" BorderThickness="1" CornerRadius="4" Padding="4"><Grid><Grid.RowDefinitions><RowDefinition Height="Auto"/><RowDefinition Height="\*"/></Grid.RowDefinitions><Border Grid.Row="0" Background="#132A1E" CornerRadius="3,3,0,0" Padding="4,2"><TextBlock Text="{Binding Title}" Foreground="White" FontWeight="Bold"/></Border><nodify:Node Grid.Row="1" Header="{Binding Title}"\n                                                      Input="{Binding Inputs}"\n                                                      Output="{Binding Outputs}"\n                                                      MinWidth="220" Background="Transparent" BorderBrush="Transparent" BorderThickness="0">\n                                     <StackPanel Margin="8">.*?</nodify:Node>\n                             </DataTemplate>'

content = re.sub(pattern3, '', content, flags=re.DOTALL)

pattern4 = r'\n                            <DataTemplate DataType="{x:Type local:CheckColorNodeViewModel}">\n                                <Border Background="#1B3B2B" BorderBrush="#2E6B4E" BorderThickness="1" CornerRadius="4" Padding="4"><Grid><Grid.RowDefinitions><RowDefinition Height="Auto"/><RowDefinition Height="\*"/></Grid.RowDefinitions><Border Grid.Row="0" Background="#132A1E" CornerRadius="3,3,0,0" Padding="4,2"><TextBlock Text="{Binding Title}" Foreground="White" FontWeight="Bold"/></Border><nodify:Node Grid.Row="1" Header="{Binding Title}"\n                                                      Input="{Binding Inputs}"\n                                                      Output="{Binding Outputs}"\n                                                      MinWidth="180" Background="Transparent" BorderBrush="Transparent" BorderThickness="0">\n                                     <StackPanel Margin="8">.*?</nodify:Node>\n                             </DataTemplate>'

content = re.sub(pattern4, '', content, flags=re.DOTALL)

with open(path, 'w', encoding='utf-8') as f:
    f.write(content)

print("Duplicates removed")