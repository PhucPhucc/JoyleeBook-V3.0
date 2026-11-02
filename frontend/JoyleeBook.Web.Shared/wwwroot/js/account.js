window.joyleeAccount = {
    // Gửi form hoàn tất đăng nhập (POST thường, tải lại trang) để server ghi cookie.
    submit(form) {
        if (!form.querySelector('input[name="__RequestVerificationToken"]')) {
            const tokenInput = document.querySelector('input[name="__RequestVerificationToken"]');
            if (tokenInput && tokenInput.value) {
                const hidden = document.createElement('input');
                hidden.type = 'hidden';
                hidden.name = '__RequestVerificationToken';
                hidden.value = tokenInput.value;
                form.appendChild(hidden);
            }
        }
        form.submit();
    }
};
