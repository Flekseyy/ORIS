
const imageInput = document.getElementById('imageInput');
const errorMessage = document.getElementById('errorMessage');
const previewContainer = document.getElementById('previewContainer');
const previewImage = document.getElementById('previewImage');

const MAX_SIZE_BYTES = 5 * 1024 * 1024;
const MAX_WIDTH = 2000;
const MAX_HEIGHT = 2000;

const ALLOWED_TYPES = [
    'image/jpeg',
    'image/png',
    'image/webp',
    'image/avif'
];

const ALLOWED_EXTENSIONS = [
    '.jpg',
    '.jpeg',
    '.png',
    '.webp',
    '.avif'
];

let previewUrl = null;

imageInput.addEventListener('change', async () => {
    resetPreview();

    const file = imageInput.files[0];

    if (!file) return;

    const extension = file.name
        .substring(file.name.lastIndexOf('.'))
        .toLowerCase();

    if (!ALLOWED_EXTENSIONS.includes(extension)) {
        return showError('Недопустимый формат изображения.');
    }

    if (file.type && !ALLOWED_TYPES.includes(file.type)) {
        return showError('Недопустимый MIME-тип изображения.');
    }

    if (file.size > MAX_SIZE_BYTES) {
        return showError('Файл слишком большой. Максимум 5 МБ.');
    }

    previewUrl = URL.createObjectURL(file);

    const image = new Image();

    image.onload = () => {
        if (image.width > MAX_WIDTH || image.height > MAX_HEIGHT) {
            resetPreview();
            imageInput.value = '';
            return showError(
                `Разрешение ${image.width}×${image.height} превышает максимум 2000×2000 px.`
            );
        }

        previewImage.src = previewUrl;
        previewContainer.classList.remove('hidden');
        errorMessage.textContent = '';
    };

    image.onerror = () => {
        previewImage.removeAttribute('src');
        previewContainer.classList.add('hidden');
        errorMessage.textContent =
            'Предпросмотр недоступен. Изображение будет проверено сервером.';
    };

    image.src = previewUrl;
});

function showError(message) {
    errorMessage.textContent = message;
    imageInput.value = '';
}

function resetPreview() {
    if (previewUrl) {
        URL.revokeObjectURL(previewUrl);
        previewUrl = null;
    }

    previewImage.removeAttribute('src');
    previewContainer.classList.add('hidden');
    errorMessage.textContent = '';
}
