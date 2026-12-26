// The text editor of RichTextEditor.razor. After changing this file, run "npm ci" and "npm run build" here.
import { Editor } from '@tiptap/core';
import StarterKit from '@tiptap/starter-kit';

const editors = new WeakMap();

const commands = {
  bold: { run: chain => chain.toggleBold(), isActive: editor => editor.isActive('bold') },
  italic: { run: chain => chain.toggleItalic(), isActive: editor => editor.isActive('italic') },
  underline: { run: chain => chain.toggleUnderline(), isActive: editor => editor.isActive('underline') },
  heading: { run: chain => chain.toggleHeading({ level: 3 }), isActive: editor => editor.isActive('heading', { level: 3 }) },
  subheading: { run: chain => chain.toggleHeading({ level: 4 }), isActive: editor => editor.isActive('heading', { level: 4 }) },
  bulletList: { run: chain => chain.toggleBulletList(), isActive: editor => editor.isActive('bulletList') },
  orderedList: { run: chain => chain.toggleOrderedList(), isActive: editor => editor.isActive('orderedList') },
  quote: { run: chain => chain.toggleBlockquote(), isActive: editor => editor.isActive('blockquote') },
  clear: { run: chain => chain.unsetAllMarks().clearNodes() },
  undo: { run: chain => chain.undo(), canRun: editor => editor.can().undo() },
  redo: { run: chain => chain.redo(), canRun: editor => editor.can().redo() }
};

export function start(root, html, label) {
  const toolbar = root.querySelector('[role=toolbar]');
  const linkButton = toolbar.querySelector('[data-link=edit]');
  const linkRow = root.querySelector('.rich-text-link');
  const linkInput = linkRow.querySelector('input');

  const editor = new Editor({
    element: root.querySelector('.rich-text-content'),
    content: html ?? '',
    // Each paragraph takes its direction from its own text, so Arabic and English can be mixed.
    textDirection: 'auto',
    extensions: [
      StarterKit.configure({
        // The same formatting as HtmlCleaner keeps in the API.
        heading: { levels: [3, 4] },
        code: false,
        codeBlock: false,
        strike: false,
        horizontalRule: false,
        trailingNode: false,
        link: {
          openOnClick: false,
          defaultProtocol: 'https',
          HTMLAttributes: { target: null, rel: null, class: null }
        }
      })
    ],
    editorProps: {
      attributes: { role: 'textbox', 'aria-multiline': 'true', 'aria-label': label },
      // Headings from Word and web pages start at h1. Ours start at h3, below the page's own.
      transformPastedHTML: pasted => pasted
        .replace(/<(\/?)h[12](?=[\s>])/gi, '<$1h3')
        .replace(/<(\/?)h[56](?=[\s>])/gi, '<$1h4'),
      // Without this, the browser leaves the page and opens a file that is dropped here.
      handleDrop: (_, event) => {
        if (!event.dataTransfer?.files.length) return false;
        event.preventDefault();
        return true;
      }
    },
    onTransaction: ({ editor }) => showState(editor)
  });

  function showState(editor) {
    for (const button of toolbar.querySelectorAll('[data-command]')) {
      const { isActive, canRun } = commands[button.dataset.command];
      if (isActive) button.setAttribute('aria-pressed', isActive(editor));
      if (canRun) button.disabled = !canRun(editor);
    }
    linkButton.setAttribute('aria-pressed', editor.isActive('link'));
  }

  function closeLinkRow() {
    linkRow.hidden = true;
    // Unlike the editor's own focus command, this one doesn't wait, so no key gets lost.
    editor.view.focus();
  }

  function applyLink() {
    let href = linkInput.value.trim();
    if (href && !/^(https?:\/\/|mailto:)/i.test(href)) href = `https://${href}`;

    closeLinkRow();
    const chain = editor.chain().extendMarkRange('link');
    if (!href) chain.unsetLink().run();
    else if (editor.state.selection.empty && !editor.isActive('link')) {
      chain.insertContent({ type: 'text', text: href, marks: [{ type: 'link', attrs: { href } }] }).run();
    }
    else chain.setLink({ href }).run();
  }

  // Keeps the selection in the text while a button is pressed.
  toolbar.addEventListener('mousedown', event => event.preventDefault());
  toolbar.addEventListener('click', event => {
    const button = event.target.closest('button');
    if (button === linkButton) {
      if (!linkRow.hidden) return closeLinkRow();
      linkRow.hidden = false;
      linkInput.value = editor.getAttributes('link').href ?? '';
      linkInput.focus();
    }
    else if (button) commands[button.dataset.command].run(editor.chain().focus()).run();
  });

  linkRow.querySelector('[data-link=apply]').addEventListener('click', applyLink);
  linkRow.querySelector('[data-link=remove]').addEventListener('click', () => {
    linkInput.value = '';
    applyLink();
  });
  linkInput.addEventListener('keydown', event => {
    if (event.key === 'Enter') applyLink();
    else if (event.key === 'Escape') closeLinkRow();
    else return;
    event.preventDefault();
    event.stopPropagation();
  });

  showState(editor);
  editors.set(root, editor);
}

/**
 * The HTML as bytes, because Blazor's connection takes long texts only as a stream. Without any text it is a space,
 * because Blazor refuses an empty stream. The API saves a space as no description.
 */
export function read(root, maxLength) {
  const editor = editors.get(root);
  return new TextEncoder().encode(editor.isEmpty ? ' ' : editor.getHTML().slice(0, maxLength));
}

export function stop(root) {
  editors.get(root)?.destroy();
  editors.delete(root);
}
