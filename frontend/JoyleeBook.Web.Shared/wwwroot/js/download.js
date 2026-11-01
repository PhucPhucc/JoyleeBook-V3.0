window.joyleeDownload = {
    // Nhận DotNetStreamReference từ Blazor Server (file đi qua SignalR theo từng chunk), tạo Blob và kích hoạt tải xuống.
    async fromStream(fileName, streamRef, contentType) {
        const buffer = await streamRef.arrayBuffer();
        const blob = new Blob([buffer], { type: contentType || "application/octet-stream" });
        const url = URL.createObjectURL(blob);
        const anchor = document.createElement("a");
        anchor.href = url;
        anchor.download = fileName || "download";
        anchor.rel = "noopener";
        document.body.appendChild(anchor);
        anchor.click();
        anchor.remove();
        setTimeout(() => URL.revokeObjectURL(url), 1000);
    }
};
