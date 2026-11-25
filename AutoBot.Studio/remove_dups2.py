path = r'c:\Projects\AutoBotIDE\AutoBot.Studio\MainWindow.xaml'
with open(path, 'r', encoding='utf-8') as f:
    lines = f.readlines()

# Find and remove duplicate broken templates
# Duplicates start at line 210 (ClickNode), 269 (SleepNode), 322 (FindImageNode), 386 (CheckColorNode)
# These are the ones that have <Grid> on one line and lack proper closing tags

# Let's find lines with duplicate pattern: <DataTemplate ...> followed by <Border...><Grid>
to_remove = set()
i = 0
while i < len(lines):
    if 'Padding="4"><Grid>' in lines[i] and '<DataTemplate' in lines[i-1] if i > 0 else False:
        # This is a broken duplicate, remove from DataTemplate start to </DataTemplate>
        start = i - 1
        j = i
        while j < len(lines) and '</DataTemplate>' not in lines[j]:
            j += 1
        if j < len(lines):
            for k in range(start, j + 1):
                to_remove.add(k)
        i = j + 1
    else:
        i += 1

new_lines = [line for idx, line in enumerate(lines) if idx not in to_remove]

with open(path, 'w', encoding='utf-8') as f:
    f.writelines(new_lines)

print(f"Removed {len(to_remove)} lines")