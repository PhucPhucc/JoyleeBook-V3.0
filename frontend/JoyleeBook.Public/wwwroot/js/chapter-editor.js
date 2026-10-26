// =============================================================================
// JoyleeBook Chapter Rich Text Editor Interop
// Engine: Quill 2.0 with DOMPurify sanitization & LocalStorage Autosave
// =============================================================================

(function () {
    const instances = new Map();

    // Register Divider blot in Quill once
    function registerCustomBlots() {
        if (!window.Quill) return;
        try {
            if (!window.Quill.__joyleeBlotsRegistered) {
                const BlockEmbed = window.Quill.import('blots/block/embed');
                class DividerBlot extends BlockEmbed {
                    static create() {
                        const node = super.create();
                        return node;
                    }
                }
                DividerBlot.blotName = 'divider';
                DividerBlot.tagName = 'hr';
                window.Quill.register(DividerBlot);
                window.Quill.__joyleeBlotsRegistered = true;
            }
        } catch (err) {
            console.warn('[JoyleeEditor] Error registering divider blot:', err);
        }
    }

    // Client-side sanitization with DOMPurify
    function sanitizeHtml(dirty) {
        if (!dirty) return '';
        if (window.DOMPurify) {
            return window.DOMPurify.sanitize(dirty, {
                ALLOWED_TAGS: [
                    'p', 'br', 'hr', 'h1', 'h2', 'h3',
                    'b', 'strong', 'i', 'em', 'u', 's', 'strike', 'del',
                    'blockquote', 'ol', 'ul', 'li', 'span', 'div', 'sub', 'sup'
                ],
                ALLOWED_ATTR: ['class', 'style'],
                ALLOWED_CSS_PROPERTIES: ['color', 'background-color', 'text-align', 'font-size', 'font-family']
            });
        }
        return dirty;
    }

    // Calculate word and character count from Quill text
    function calculateStats(quill) {
        const text = quill.getText();
        const trimmed = text.trim();
        const charCount = trimmed.length;
        const wordCount = trimmed ? trimmed.split(/\s+/).filter(Boolean).length : 0;
        return { charCount, wordCount };
    }

    // Inject SVG icons for custom buttons
    function setupCustomToolbarIcons(toolbarElement) {
        if (!toolbarElement) return;

        const icons = {
            '.ql-divider': '<svg viewBox="0 0 18 18"><line class="ql-stroke" x1="2" x2="16" y1="9" y2="9" stroke-width="2"></line></svg>',
            '.ql-undo': '<svg viewBox="0 0 18 18"><polygon class="ql-fill ql-stroke" points="6 10 2 6 6 2 6 10"></polygon><path class="ql-stroke" d="M16,13.5 C16,9.5 12.5,6 8,6 L2,6" stroke-width="2" fill="none"></path></svg>',
            '.ql-redo': '<svg viewBox="0 0 18 18"><polygon class="ql-fill ql-stroke" points="12 10 16 6 12 2 12 10"></polygon><path class="ql-stroke" d="M2,13.5 C2,9.5 5.5,6 10,6 L16,6" stroke-width="2" fill="none"></path></svg>'
        };

        for (const [selector, svgHtml] of Object.entries(icons)) {
            const btn = toolbarElement.querySelector(selector);
            if (btn && !btn.hasChildNodes()) {
                btn.innerHTML = svgHtml;
            }
        }

        // Add helpful title tooltips in Vietnamese
        const tooltips = {
            '.ql-bold': 'In đậm (Ctrl+B)',
            '.ql-italic': 'In nghiêng (Ctrl+I)',
            '.ql-underline': 'Gạch chân (Ctrl+U)',
            '.ql-strike': 'Gạch ngang',
            '.ql-header': 'Định dạng đề mục',
            '.ql-color': 'Màu chữ',
            '.ql-background': 'Màu nền highlight',
            '.ql-align': 'Căn lề',
            '.ql-list[value="ordered"]': 'Danh sách số',
            '.ql-list[value="bullet"]': 'Danh sách chấm',
            '.ql-blockquote': 'Trích dẫn',
            '.ql-divider': 'Đường kẻ ngang',
            '.ql-clean': 'Xóa định dạng',
            '.ql-undo': 'Hoàn tác (Ctrl+Z)',
            '.ql-redo': 'Làm lại (Ctrl+Y)'
        };

        for (const [sel, title] of Object.entries(tooltips)) {
            const el = toolbarElement.querySelector(sel);
            if (el && !el.getAttribute('title')) {
                el.setAttribute('title', title);
                el.setAttribute('aria-label', title);
            }
        }
    }

    window.joyleeChapterEditor = {
        init: function (containerId, options, dotNetRef) {
            registerCustomBlots();

            const container = document.getElementById(containerId);
            if (!container) {
                console.error('[JoyleeEditor] Container not found:', containerId);
                return;
            }

            // Cleanup any existing instance
            if (instances.has(containerId)) {
                this.destroy(containerId);
            }

            // Custom curated toolbar options matching Word-like capabilities
            const toolbarOptions = [
                [{ 'header': [1, 2, 3, false] }],
                ['bold', 'italic', 'underline', 'strike'],
                [{ 'color': [] }, { 'background': [] }],
                [{ 'align': '' }, { 'align': 'center' }, { 'align': 'right' }, { 'align': 'justify' }],
                [{ 'list': 'ordered' }, { 'list': 'bullet' }],
                ['blockquote', 'divider'],
                ['clean'],
                ['undo', 'redo']
            ];

            const quill = new window.Quill(container, {
                theme: 'snow',
                placeholder: options.placeholder || 'Nhập nội dung chương tại đây...',
                readOnly: !!options.readOnly,
                modules: {
                    toolbar: {
                        container: toolbarOptions,
                        handlers: {
                            undo: function () {
                                quill.history.undo();
                            },
                            redo: function () {
                                quill.history.redo();
                            },
                            divider: function () {
                                const range = quill.getSelection(true);
                                quill.insertEmbed(range.index, 'divider', true, window.Quill.sources.USER);
                                quill.setSelection(range.index + 1, window.Quill.sources.SILENT);
                            }
                        }
                    },
                    history: {
                        delay: 1000,
                        maxStack: 100,
                        userOnly: true
                    }
                }
            });

            // Set up icons and tooltips
            const toolbarEl = container.parentElement.querySelector('.ql-toolbar');
            setupCustomToolbarIcons(toolbarEl);

            // Set initial content if provided
            if (options.initialContent) {
                quill.root.innerHTML = sanitizeHtml(options.initialContent);
            }

            let debounceTimer = null;
            let autosaveTimer = null;
            let isInternalUpdate = false;

            // Handle text change
            quill.on('text-change', function (delta, oldDelta, source) {
                if (isInternalUpdate) return;

                const stats = calculateStats(quill);
                const rawHtml = quill.root.innerHTML;
                // If content is just an empty paragraph, normalize to empty string
                const cleanHtml = (rawHtml === '<p><br></p>' || rawHtml === '<p></p>') ? '' : sanitizeHtml(rawHtml);

                // Notify Blazor with debounce
                clearTimeout(debounceTimer);
                debounceTimer = setTimeout(() => {
                    dotNetRef.invokeMethodAsync('OnContentChanged', cleanHtml, stats.wordCount, stats.charCount);
                }, 200);

                // Autosave to LocalStorage if draftKey is provided
                if (options.draftKey) {
                    clearTimeout(autosaveTimer);
                    autosaveTimer = setTimeout(() => {
                        try {
                            const draftData = {
                                content: cleanHtml,
                                wordCount: stats.wordCount,
                                charCount: stats.charCount,
                                timestamp: new Date().toISOString()
                            };
                            localStorage.setItem(options.draftKey, JSON.stringify(draftData));
                            const timeStr = new Date().toLocaleTimeString();
                            dotNetRef.invokeMethodAsync('OnDraftSaved', timeStr);
                        } catch (e) {
                            console.warn('[JoyleeEditor] Autosave error:', e);
                        }
                    }, 1000);
                }
            });

            // Store instance
            instances.set(containerId, {
                quill,
                container,
                dotNetRef,
                debounceTimer,
                autosaveTimer,
                setInternalContent: function (html) {
                    isInternalUpdate = true;
                    quill.root.innerHTML = sanitizeHtml(html || '');
                    isInternalUpdate = false;
                    const stats = calculateStats(quill);
                    return stats;
                }
            });

            // Return initial stats
            const initialStats = calculateStats(quill);
            return initialStats;
        },

        setContent: function (containerId, html) {
            const instance = instances.get(containerId);
            if (instance) {
                const stats = instance.setInternalContent(html);
                return stats;
            }
            return null;
        },

        getContent: function (containerId) {
            const instance = instances.get(containerId);
            if (instance) {
                const rawHtml = instance.quill.root.innerHTML;
                if (rawHtml === '<p><br></p>' || rawHtml === '<p></p>') return '';
                return sanitizeHtml(rawHtml);
            }
            return '';
        },

        getDraft: function (draftKey) {
            if (!draftKey) return null;
            try {
                const item = localStorage.getItem(draftKey);
                if (item) {
                    return JSON.parse(item);
                }
            } catch (e) {
                console.warn('[JoyleeEditor] Error reading draft:', e);
            }
            return null;
        },

        clearDraft: function (draftKey) {
            if (!draftKey) return;
            try {
                localStorage.removeItem(draftKey);
            } catch (e) {
                console.warn('[JoyleeEditor] Error clearing draft:', e);
            }
        },

        destroy: function (containerId) {
            const instance = instances.get(containerId);
            if (instance) {
                clearTimeout(instance.debounceTimer);
                clearTimeout(instance.autosaveTimer);
                instances.delete(containerId);
            }
        }
    };
})();
