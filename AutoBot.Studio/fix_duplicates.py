path = r'c:\Projects\AutoBotIDE\AutoBot.Studio\MainWindow.xaml'
with open(path, 'r', encoding='utf-8') as f:
    content = f.read()

# Remove duplicate broken ClickNode template (starts after the fixed one ending with </DataTemplate> and ends before <!-- Node Template for SleepNode -->)
# The pattern is: a broken template that starts with <DataTemplate DataType="{x:Type local:ClickNodeViewModel}"> and has <Grid><Grid.RowDefinitions> on one line
import re

# Remove duplicate ClickNode (broken one-liner)
content = re.sub(
    r'\n                            <DataTemplate DataType="{x:Type local:ClickNodeViewModel}">\n                                <Border Background="#1B3B2B" BorderBrush="#2E6B4E" BorderThickness="1" CornerRadius="4" Padding="4"><Grid>',
    '',
    content
)

# Remove duplicate SleepNode
content = re.sub(
    r'\n                            <DataTemplate DataType="{x:Type local:SleepNodeViewModel}">\n                                <Border Background="#1B3B2B" BorderBrush="#2E6B4E" BorderThickness="1" CornerRadius="4" Padding="4"><Grid>',
    '',
    content
)

# Remove duplicate FindImageNode
content = re.sub(
    r'\n                            <DataTemplate DataType="{x:Type local:FindImageNodeViewModel}">\n                                <Border Background="#1B3B2B" BorderBrush="#2E6B4E" BorderThickness="1" CornerRadius="4" Padding="4"><Grid>',
    '',
    content
)

# Remove duplicate CheckColorNode
content = re.sub(
    r'\n                            <DataTemplate DataType="{x:Type local:CheckColorNodeViewModel}">\n                                <Border Background="#1B3B2B" BorderBrush="#2E6B4E" BorderThickness="1" CornerRadius="4" Padding="4"><Grid>',
    '',
    content
)

with open(path, 'w', encoding='utf-8') as f:
    f.write(content)

print("Duplicates removed")