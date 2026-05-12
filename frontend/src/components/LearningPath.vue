<template>
  <div class="learning-path-card">
    <div class="card-header">
      <div class="header-icon">🗺️</div>
      <div class="header-info">
        <h3>学习路径</h3>
        <p class="header-subtitle">共 {{ path.length }} 天学习计划</p>
      </div>
    </div>
    
    <div v-if="path && path.length > 0" class="path-timeline">
      <div class="timeline-line"></div>
      <div 
        v-for="(item, index) in path" 
        :key="index" 
        class="timeline-item"
      >
        <div class="timeline-node">
          <div class="node-dot"></div>
          <div class="node-number">{{ index + 1 }}</div>
        </div>
        <div class="timeline-content">
          <div class="content-header">
            <span class="content-title">{{ item.goal || `第 ${index + 1} 天学习目标` }}</span>
            <span class="content-duration">{{ item.duration || '约 1 小时' }}</span>
          </div>
          <p class="content-body">{{ item.content || item.description || '暂无详细内容' }}</p>
          <div class="content-footer">
            <span class="progress-badge">📚 学习进度</span>
            <div class="mini-progress">
              <div class="mini-fill" :style="{ width: getProgress(index) }"></div>
            </div>
          </div>
        </div>
      </div>
    </div>
    
    <div v-else class="empty-state">
      <div class="empty-icon">🗓️</div>
      <p>暂无学习路径</p>
      <p class="empty-hint">开始对话以生成个性化学习路径</p>
    </div>
  </div>
</template>

<script setup>
defineProps({
  path: {
    type: Array,
    default: () => []
  }
})

function getProgress(index) {
  const progress = Math.min((index + 1) * 15, 100)
  return `${progress}%`
}
</script>

<style scoped>
.learning-path-card {
  background: rgba(255, 255, 255, 0.08);
  border-radius: 16px;
  padding: 20px;
  border: 1px solid rgba(255, 255, 255, 0.1);
}

.card-header {
  display: flex;
  align-items: center;
  gap: 12px;
  margin-bottom: 20px;
}

.header-icon {
  width: 44px;
  height: 44px;
  border-radius: 12px;
  background: linear-gradient(135deg, #43e97b 0%, #38f9d7 100%);
  display: flex;
  align-items: center;
  justify-content: center;
  font-size: 24px;
}

.header-info h3 {
  margin: 0;
  font-size: 16px;
  font-weight: 600;
  color: white;
}

.header-subtitle {
  margin: 4px 0 0 0;
  font-size: 12px;
  color: rgba(255, 255, 255, 0.6);
}

.path-timeline {
  position: relative;
  padding-left: 20px;
}

.timeline-line {
  position: absolute;
  left: 7px;
  top: 15px;
  bottom: 15px;
  width: 3px;
  background: linear-gradient(180deg, #43e97b 0%, #38f9d7 100%);
  border-radius: 2px;
}

.timeline-item {
  display: flex;
  gap: 16px;
  margin-bottom: 20px;
  position: relative;
}

.timeline-item:last-child {
  margin-bottom: 0;
}

.timeline-node {
  position: relative;
  z-index: 1;
}

.node-dot {
  width: 18px;
  height: 18px;
  border-radius: 50%;
  background: linear-gradient(135deg, #43e97b 0%, #38f9d7 100%);
  border: 3px solid rgba(255, 255, 255, 0.2);
  box-shadow: 0 0 0 3px rgba(67, 233, 123, 0.3);
}

.node-number {
  position: absolute;
  top: 50%;
  left: 50%;
  transform: translate(-50%, -50%);
  font-size: 10px;
  font-weight: 700;
  color: #1f2937;
}

.timeline-content {
  flex: 1;
  background: rgba(255, 255, 255, 0.08);
  border-radius: 12px;
  padding: 14px;
  border: 1px solid rgba(255, 255, 255, 0.1);
}

.content-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 8px;
}

.content-title {
  font-size: 14px;
  font-weight: 600;
  color: white;
}

.content-duration {
  font-size: 12px;
  color: #4ade80;
  background: rgba(74, 222, 128, 0.15);
  padding: 3px 10px;
  border-radius: 10px;
}

.content-body {
  margin: 0;
  font-size: 13px;
  color: rgba(255, 255, 255, 0.8);
  line-height: 1.6;
}

.content-footer {
  display: flex;
  align-items: center;
  gap: 10px;
  margin-top: 12px;
  padding-top: 12px;
  border-top: 1px solid rgba(255, 255, 255, 0.1);
}

.progress-badge {
  font-size: 12px;
  color: rgba(255, 255, 255, 0.6);
}

.mini-progress {
  flex: 1;
  height: 4px;
  background: rgba(255, 255, 255, 0.1);
  border-radius: 2px;
  overflow: hidden;
}

.mini-fill {
  height: 100%;
  background: linear-gradient(90deg, #43e97b 0%, #38f9d7 100%);
  border-radius: 2px;
  transition: width 0.5s ease;
}

.empty-state {
  text-align: center;
  padding: 30px 20px;
}

.empty-icon {
  font-size: 40px;
  margin-bottom: 12px;
}

.empty-state p {
  margin: 0;
  color: rgba(255, 255, 255, 0.7);
  font-size: 14px;
}

.empty-hint {
  font-size: 12px !important;
  color: rgba(255, 255, 255, 0.5) !important;
  margin-top: 8px !important;
}
</style>
