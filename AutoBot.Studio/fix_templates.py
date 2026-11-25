import re

path = r'c:\Projects\AutoBotIDE\AutoBot.Studio\MainWindow.xaml'
with open(path, 'r', encoding='utf-8') as f:
    content = f.read()

# Fix ClickNode: add Background/Transparent to nodify:Node (first occurrence of MinWidth="180">)
content = content.replace('MinWidth="180">', 'MinWidth="180" Background="Transparent" BorderBrush="Transparent" BorderThickness="0">', 1)

# Fix SleepNode: add Background/Transparent to nodify:Node (second occurrence)
content = content.replace('MinWidth="160">', 'MinWidth="160" Background="Transparent" BorderBrush="Transparent" BorderThickness="0">', 1)

# Fix FindImageNode: add Background/Transparent to nodify:Node
content = content.replace('MinWidth="220">', 'MinWidth="220" Background="Transparent" BorderBrush="Transparent" BorderThickness="0">', 1)

# Fix CheckColorNode: add Background/Transparent to nodify:Node
content = content.replace('MinWidth="180" Background="#2D2D30"', 'MinWidth="180" Background="Transparent" BorderBrush="Transparent" BorderThickness="0"', 1)
# Also fix LogNode's MinWidth="180">
content = content.replace('MinWidth="180">', 'MinWidth="180" Background="Transparent" BorderBrush="Transparent" BorderThickness="0">', 1)

# Now fix each template ending - add closing tags, × button, context menu border
# For ClickNode - replace </nodify:Node> followed by </DataTemplate> (the ClickNode one)
# We need to be more surgical. Let's match each template section.

with open(path, 'w', encoding='utf-8') as f:
    f.write(content)

print("Step 1 done - Background/Transparent added to nodify:Nodde elements")