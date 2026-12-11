// Keep this rich-text policy aligned with Utilities/HtmlSanitizer.cs.
const allowedTags = new Set('p div span br h1 h2 h3 h4 h5 h6 b strong i em s u del sub sup blockquote pre code ul ol li a img table thead tbody tfoot tr td th caption hr font'.split(' '));
const droppedTags = new Set('script style iframe object embed form svg math meta base link template noscript'.split(' '));
const dataImage = /^data:image\/(?:png|jpeg|jpg|gif|webp);base64,[a-z0-9+/]*={0,2}$/i;
const color = /^(?:[a-z]+|#[0-9a-f]{3,8}|(?:rgb|rgba|hsl|hsla)\([0-9.,% /+-]+\))$/;

export function sanitizeUrl(value, image = false) {
  value = (value || '').trim().replace(/[\u0000-\u001f\u007f-\u009f]/g, '');
  if (!value) return '#';
  if (image && dataImage.test(value)) return value;
  const scheme = /^([a-z][a-z0-9+.\-]*):/i.exec(value);
  return scheme && !/^(https?|mailto|tel)$/i.test(scheme[1]) ? '#' : value;
}

function safeStyle(value) {
  const result = [];
  for (const declaration of value.split(';')) {
    const separator = declaration.indexOf(':');
    if (separator < 0) continue;
    const name = declaration.slice(0, separator).trim().toLowerCase();
    const content = declaration.slice(separator + 1).trim().toLowerCase();
    const allowed = name === 'text-align' ? /^(left|right|center|justify|start|end)$/.test(content)
      : name === 'font-weight' ? /^(normal|bold|400|700)$/.test(content)
      : name === 'font-style' ? /^(normal|italic)$/.test(content)
      : name === 'text-decoration' ? /^(none|underline|line-through)$/.test(content)
      : (name === 'color' || name === 'background-color') && color.test(content);
    if (allowed) result.push(name + ':' + content);
  }
  return result.join(';');
}

export function sanitizeHtml(html) {
  const template = document.createElement('template');
  template.innerHTML = html || '';
  for (const element of Array.from(template.content.querySelectorAll('*')).reverse()) {
    const tag = element.localName;
    if (element.namespaceURI !== 'http://www.w3.org/1999/xhtml' || droppedTags.has(tag)) {
      element.remove();
      continue;
    }
    if (!allowedTags.has(tag)) {
      element.replaceWith(...element.childNodes);
      continue;
    }
    for (const attribute of Array.from(element.attributes)) {
      const { name, value } = attribute;
      element.removeAttribute(name);
      if (name === 'title' || name === 'alt') element.setAttribute(name, value);
      else if ((tag === 'a' && name === 'href') || (tag === 'img' && name === 'src')) element.setAttribute(name, sanitizeUrl(value, tag === 'img'));
      else if (/^(width|height|colspan|rowspan|start)$/.test(name) && /^\s*\+?\d+\s*$/.test(value) && Number(value) > 0 && Number(value) <= 10000) element.setAttribute(name, String(Number(value)));
      else if (name === 'dir' && /^(ltr|rtl|auto)$/.test(value)) element.setAttribute(name, value);
      else if (name === 'class' && /^(omni-md-table|language-[a-zA-Z0-9_-]+)$/.test(value)) element.setAttribute(name, value);
      else if (name === 'style') {
        const style = safeStyle(value);
        if (style) element.setAttribute(name, style);
      } else if (tag === 'a' && name === 'target' && value === '_blank') element.setAttribute(name, value);
    }
    if (element.getAttribute('target') === '_blank') element.setAttribute('rel', 'noopener noreferrer');
  }
  const walker = document.createTreeWalker(template.content, NodeFilter.SHOW_COMMENT);
  const comments = [];
  while (walker.nextNode()) comments.push(walker.currentNode);
  for (const comment of comments) comment.remove();
  return template.innerHTML;
}
