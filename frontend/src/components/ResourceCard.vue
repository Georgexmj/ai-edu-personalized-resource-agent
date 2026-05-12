<template>
  <div class="resource-card" @click="$emit('view', resource)">
    <div class="card-icon">{{ getIcon(resource.type) }}</div>
    <div class="card-content">
      <h4 class="card-title">{{ resource.title || '学习资源' }}</h4>
      <p class="card-summary">{{ resource.summary || '点击查看详情' }}</p>
      <div class="card-footer">
        <span class="type-badge">{{ getTypeName(resource.type) }}</span>
        <span class="action-icon">→</span>
      </div>
    </div>
  </div>
</template>

<script setup>
defineProps({
  resource: {
    type: Object,
    default: () => ({})
  }
})

defineEmits(['view'])

function getIcon(type) {
  const icons = {
    document: '📄',
    mindmap: '🧠',
    quiz: '📝',
    ppt: '📊',
    code: '💻',
    video: '🎬',
    article: '📑'
  }
  return icons[type] || '📄'
}

function getTypeName(type) {
  const names = {
    document: '文档',
    mindmap: '思维导图',
    quiz: '测验',
    ppt: '演示文稿',
    code: '代码',
    video: '视频',
    article: '文章'
  }
  return names[type] || '资源'
}
</script>

<style scoped>
.resource-card {
  display: flex;
  align-items: center;
  gap: 14px;
  background: rgba(255, 255, 255, 0.95);
  border-radius: 14px;
  padding: 16px;
  cursor: pointer;
  transition: all 0.3s ease;
  border: 1px solid #e5e7eb;
}

.resource-card:hover {
  transform: translateY(-4px);
  box-shadow: 0 12px 30px rgba(102, 126, 234, 0.15);
  border-color: rgba(102, 126, 234, 0.3);
}

.card-icon {
  width: 48px;
  height: 48px;
  border-radius: 12px;
  background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
  display: flex;
  align-items: center;
  justify-content: center;
  font-size: 24px;
  flex-shrink: 0;
}

.card-content {
  flex: 1;
  min-width: 0;
}

.card-title {
  margin: 0 0 6px 0;
  font-size: 15px;
  font-weight: 600;
  color: #1f2937;
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}

.card-summary {
  margin: 0 0 10px 0;
  font-size: 13px;
  color: #6b7280;
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}

.card-footer {
  display: flex;
  justify-content: space-between;
  align-items: center;
}

.type-badge {
  font-size: 12px;
  color: #667eea;
  background: rgba(102, 126, 234, 0.1);
  padding: 4px 10px;
  border-radius: 8px;
}

.action-icon {
  font-size: 16px;
  color: #9ca3af;
  transition: transform 0.3s ease;
}

.resource-card:hover .action-icon {
  transform: translateX(4px);
  color: #667eea;
}
</style>
