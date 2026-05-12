#!/usr/bin/env python3
# 修复MockLLM的invoke方法

with open('/app/core/llm_factory.py', 'r', encoding='utf-8') as f:
    content = f.read()

# 找到并替换旧的last_message行
old_line = '        last_message = messages[-1].content if messages else ""'
new_lines = '''        # 支持两种格式：字典列表或带有content属性的对象列表
        if not messages:
            last_message = ""
        elif isinstance(messages[-1], dict):
            last_message = messages[-1].get("content", "")
        else:
            last_message = messages[-1].content if hasattr(messages[-1], 'content') else ""'''

content = content.replace(old_line, new_lines)

with open('/app/core/llm_factory.py', 'w', encoding='utf-8') as f:
    f.write(content)

print("修复完成！")
