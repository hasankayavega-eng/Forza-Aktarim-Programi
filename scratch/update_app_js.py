import os

path = r'D:\Basic Program\Projeler\221-OTEL\Otel\WebDashboard\app.js'
with open(path, 'r', encoding='utf-8') as f:
    content = f.read()

content = content.replace("const url = '/api/license/status'", "const url = API_BASE_URL + '/api/license/status'")
content = content.replace("fetch('/api/license/refresh'", "fetch(API_BASE_URL + '/api/license/refresh'")
content = content.replace("fetch('/api/license/activate'", "fetch(API_BASE_URL + '/api/license/activate'")

with open(path, 'w', encoding='utf-8') as f:
    f.write(content)

print("Updated app.js successfully!")
