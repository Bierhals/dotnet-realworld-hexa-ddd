/* eslint-disable antfu/consistent-list-newline */
import DOMPurify from 'dompurify'
import { marked } from 'marked'

const allowedTags = ['a', 'article', 'b', 'blockquote', 'br', 'caption', 'code', 'del', 'details', 'div', 'em',
  'h1', 'h2', 'h3', 'h4', 'h5', 'h6', 'hr', 'i', 'img', 'input', 'ins', 'kbd', 'li', 'main',
  'ol', 'p', 'pre', 'section', 'span', 'strike', 'strong', 'sub', 'summary', 'sup',
  'table', 'tbody', 'td', 'th', 'thead', 'tr', 'u', 'ul']

const allowedAttributes: Record<string, string[]> = {
  a: ['href', 'name', 'target', 'title'],
  img: ['src', 'alt', 'title'],
  i: ['class'],
  h1: ['id'], h2: ['id'], h3: ['id'], h4: ['id'], h5: ['id'], h6: ['id'],
  ol: ['start'],
  code: ['class'],
  th: ['align', 'rowspan'],
  td: ['align'],
  input: ['disabled', 'type', 'checked'],
}

// Dedicated instance so the hooks below don't affect other DOMPurify users.
const purify = DOMPurify(globalThis)

// DOMPurify only supports a global attribute allowlist; restrict attributes per tag here.
purify.addHook('uponSanitizeAttribute', (node, data) => {
  const allowed = allowedAttributes[node.nodeName.toLowerCase()] ?? []
  if (!allowed.includes(data.attrName))
    data.keepAttr = false
})

// Only keep inputs that marked renders for task lists (disabled checkboxes).
purify.addHook('uponSanitizeElement', (node, data) => {
  if (data.tagName !== 'input' || !(node instanceof Element)) return

  const isChecklistItem = node.getAttribute('type') === 'checkbox' && node.hasAttribute('disabled')
  if (!isChecklistItem)
    node.remove()
})

function renderMarkdown(markdown?: string): string {
  if (!markdown) return ''

  const html = marked(markdown, { async: false })

  return purify.sanitize(html, {
    ALLOWED_TAGS: allowedTags,
    ALLOWED_ATTR: [...new Set(Object.values(allowedAttributes).flat())],
  })
}

export default renderMarkdown
