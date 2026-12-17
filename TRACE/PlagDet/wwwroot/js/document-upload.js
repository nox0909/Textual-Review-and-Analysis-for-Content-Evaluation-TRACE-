
const fileInput = /** @type {HTMLInputElement | null} */ (
    document.getElementById("documentFile")
);

const dropZone = /** @type {HTMLDivElement | null} */ (
    document.getElementById("uploadDropZone")
);

const filePreview = /** @type {HTMLDivElement | null} */ (
    document.getElementById("filePreview")
);

const fileNameDisplay = document.getElementById("selectedFileName");
const fileSizeDisplay = document.getElementById("selectedFileSize");

const removeFileButton = /** @type {HTMLButtonElement | null} */ (
    document.getElementById("removeFileButton")
);

// Make sure all required elements exist.
if (
    !fileInput ||
    !dropZone ||
    !filePreview ||
    !fileNameDisplay ||
    !fileSizeDisplay ||
    !removeFileButton
) {
    console.error("TRACE upload elements could not be found.");
} else {

    // DISPLAY SELECTED FILE
    /**
     * @param {File} file
     */
    function showFile(file) {

        fileNameDisplay.textContent = file.name;

        const size = file.size < 1024 * 1024
            ? (file.size / 1024).toFixed(1) + " KB"
            : (file.size / (1024 * 1024)).toFixed(2) + " MB";

        fileSizeDisplay.textContent = size + " · Ready to upload";

        filePreview.hidden = false;
    }

    // WHEN A FILE IS SELECTED
    fileInput.addEventListener("change", function () {

        const selectedFile = fileInput.files?.[0];

        if (selectedFile) {
            showFile(selectedFile);
        }

    });

    // DRAG AND DROP HIGHLIGHTING
    ["dragenter", "dragover"].forEach(eventName => {

        dropZone.addEventListener(eventName, function (event) {

            event.preventDefault();
            event.stopPropagation();

            dropZone.classList.add("drag-active");

        });

    });

    ["dragleave", "drop"].forEach(eventName => {

        dropZone.addEventListener(eventName, function (event) {

            event.preventDefault();
            event.stopPropagation();

            dropZone.classList.remove("drag-active");

        });

    });

    // RECEIVE DROPPED FILE
    dropZone.addEventListener("drop", function (event) {

        event.preventDefault();

        const dragEvent = /** @type {DragEvent} */ (event);
        const files = dragEvent.dataTransfer?.files;

        if (files && files.length > 0) {

            const transfer = new DataTransfer();

            transfer.items.add(files[0]);

            fileInput.files = transfer.files;

            showFile(files[0]);
        }

    });

    // REMOVE ATTACHED FILE
    removeFileButton.addEventListener("click", function () {

        fileInput.value = "";

        filePreview.hidden = true;

        fileNameDisplay.textContent = "Document";

        fileSizeDisplay.textContent = "0 KB · Ready to upload";

    });

}
