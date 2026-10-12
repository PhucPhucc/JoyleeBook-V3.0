window.joyleeTime = {
    // Số phút lệch so với UTC theo múi giờ trình duyệt (Việt Nam = 420).
    utcOffsetMinutes() {
        return -new Date().getTimezoneOffset();
    }
};
