<script setup lang="ts">
import { computed, onMounted, watch, ref } from 'vue'
import MarkdownIt from 'markdown-it'
import hljs from 'highlight.js'
import 'highlight.js/styles/github-dark.css'

const props = defineProps<{
  content: string
  isUser: boolean
}>()

const md = new MarkdownIt({
  html: false,
  breaks: true,
  linkify: true,
  highlight(str: string, lang: string) {
    if (lang && hljs.getLanguage(lang)) {
      try {
        return `<pre class="hljs"><code>${hljs.highlight(str, { language: lang, ignoreIllegals: true }).value}</code></pre>`
      } catch { /* fall through */ }
    }
    return `<pre class="hljs"><code>${md.utils.escapeHtml(str)}</code></pre>`
  },
})

const renderedHtml = computed(() => {
  return md.render(props.content)
})
</script>

<template>
  <div
    class="markdown-body"
    :class="{ 'text-white [&_code]:bg-white/10 [&_code]:text-amber-200 [&_a]:text-blue-200': isUser }"
    v-html="renderedHtml"
  />
</template>
