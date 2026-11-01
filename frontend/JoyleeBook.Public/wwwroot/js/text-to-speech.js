window.joyleeTextToSpeech = (() => {
    const excludedTags = new Set([
        "SCRIPT", "STYLE", "NOSCRIPT", "TEMPLATE", "SVG", "MATH",
        "CANVAS", "IFRAME", "OBJECT", "EMBED", "PRE", "CODE", "KBD", "SAMP"
    ]);
    const blockTags = new Set([
        "ADDRESS", "ARTICLE", "ASIDE", "BLOCKQUOTE", "DD", "DIV", "DL",
        "DT", "FIELDSET", "FIGCAPTION", "FIGURE", "FOOTER", "FORM",
        "H1", "H2", "H3", "H4", "H5", "H6", "HEADER", "LI", "MAIN",
        "OL", "P", "SECTION", "TABLE", "TBODY", "TD", "TFOOT", "TH",
        "THEAD", "TR", "UL"
    ]);
    const chunkLimit = 1800;
    let activeRun = 0;
    let dotNetReference = null;

    function collectText(node) {
        if (node.nodeType === Node.TEXT_NODE) return node.nodeValue || "";
        if (node.nodeType !== Node.ELEMENT_NODE) return "";

        const element = node;
        if (excludedTags.has(element.tagName) ||
            element.hidden ||
            element.getAttribute("aria-hidden")?.toLowerCase() === "true") {
            return "";
        }
        if (element.tagName === "BR") return "\n";

        const content = Array.from(element.childNodes, collectText).join("");
        return blockTags.has(element.tagName) ? `\n${content}\n` : content;
    }

    function extractText(html) {
        const parsed = new DOMParser().parseFromString(html, "text/html");
        return collectText(parsed.body)
            .replace(/[ \t\f\v]+/g, " ")
            .replace(/ *\n */g, "\n")
            .replace(/\n{3,}/g, "\n\n")
            .trim();
    }

    function splitText(text) {
        const chunks = [];
        let remaining = text;
        while (remaining.length > chunkLimit) {
            let end = remaining.lastIndexOf(" ", chunkLimit);
            if (end <= 0) end = chunkLimit;
            chunks.push(remaining.slice(0, end).trim());
            remaining = remaining.slice(end).trim();
        }
        if (remaining) chunks.push(remaining);
        return chunks;
    }

    function notifyEnded(run, failed) {
        if (run !== activeRun) return;
        activeRun++;
        const reference = dotNetReference;
        dotNetReference = null;
        if (reference) {
            reference.invokeMethodAsync("OnSpeechEnded", failed).catch(() => { });
        }
    }

    function speakNext(run, chunks, index) {
        if (run !== activeRun) return;
        if (index >= chunks.length) {
            notifyEnded(run, false);
            return;
        }

        const utterance = new SpeechSynthesisUtterance(chunks[index]);
        utterance.lang = document.documentElement.lang || navigator.language;
        utterance.onend = () => speakNext(run, chunks, index + 1);
        utterance.onerror = event => {
            if (event.error !== "canceled" && event.error !== "interrupted") {
                notifyEnded(run, true);
            } else {
                notifyEnded(run, false);
            }
        };
        window.speechSynthesis.speak(utterance);
    }

    function start(reference, title, contentElementId) {
        if (!("speechSynthesis" in window) || !("SpeechSynthesisUtterance" in window)) {
            return "unsupported";
        }

        const contentElement = document.getElementById(contentElementId);
        const text = [extractText(title || ""), extractText(contentElement?.innerHTML || "")]
            .filter(part => part && part.trim())
            .join(". ");
        const chunks = splitText(text);
        if (chunks.length === 0) return "empty";

        window.speechSynthesis.cancel();
        activeRun++;
        dotNetReference = reference;
        speakNext(activeRun, chunks, 0);
        return "started";
    }

    function pause() {
        if (!("speechSynthesis" in window)) return;
        window.speechSynthesis.pause();
    }

    function resume() {
        if (!("speechSynthesis" in window)) return;
        window.speechSynthesis.resume();
    }

    function stop() {
        activeRun++;
        dotNetReference = null;
        if ("speechSynthesis" in window) window.speechSynthesis.cancel();
    }

    return { start, pause, resume, stop };
})();
