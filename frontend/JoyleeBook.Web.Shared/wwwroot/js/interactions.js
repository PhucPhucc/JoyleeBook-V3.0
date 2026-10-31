// Bắt click trên phần tử có data-jl-track rồi báo về circuit Blazor; .NET gom lại và gửi nền tới Analytics,
// nên click/điều hướng không phải chờ. Dùng capture để vẫn nhận khi component khác chặn lan truyền sự kiện.
window.joyleeInteractions = (() => {
    let reference = null;

    function onClick(event) {
        const element = event.target instanceof Element ? event.target.closest('[data-jl-track]') : null;
        if (!reference || !element) return;

        const { jlTrack, jlSeries, jlChapter } = element.dataset;
        reference.invokeMethodAsync('TrackClick', jlTrack, jlSeries ?? null, jlChapter ?? null).catch(() => { });
    }

    return {
        attach(dotNetReference) {
            reference = dotNetReference;
            document.removeEventListener('click', onClick, true);
            document.addEventListener('click', onClick, true);
        },
        detach() {
            reference = null;
            document.removeEventListener('click', onClick, true);
        }
    };
})();
