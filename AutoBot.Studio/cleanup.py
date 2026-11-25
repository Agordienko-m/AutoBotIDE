path = r'c:\Projects\AutoBotIDE\AutoBot.Studio\MainWindow.xaml'
with open(path, 'r', encoding='utf-8') as f:
    lines = f.readlines()

to_remove = set()
i = 0
while i < len(lines):
    if i > 0 and '<DataTemplate' in lines[i-1] and 'Padding="4"><Grid>' in lines[i]:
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
    else:
        i += 1

new_lines = [line for idx, line in enumerate(lines) if idx not in to_remove]

with open(path, 'w', encoding='utf-8') as f:
    f.writelines(new_lines)

print(f"Removed {len(to_remove)} lines")