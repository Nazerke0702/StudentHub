(() => {
    const input = document.getElementById('ProfileImage');
    const preview = document.getElementById('imagePreview');
    const placeholder = document.getElementById('previewPlaceholder');
    if (!input || !preview) return;
    input.addEventListener('change', () => {
        const file = input.files && input.files[0];
        if (!file) return;
        if (!['image/jpeg', 'image/png'].includes(file.type) || file.size > 2 * 1024 * 1024) {
            input.value = '';
            window.alert('JPEG немесе PNG суретін таңдаңыз. Өлшемі 2 МБ-тан аспауы керек.');
            return;
        }
        const reader = new FileReader();
        reader.onload = event => { preview.src = event.target.result; preview.classList.remove('d-none'); placeholder?.classList.add('d-none'); };
        reader.readAsDataURL(file);
    });
})();
