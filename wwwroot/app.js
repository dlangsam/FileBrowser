// Current path we're browsing
let currentPath = '';

// Escape HTML to prevent XSS
function escapeHtml(unsafe) {
    return unsafe
        .replace(/&/g, "&amp;")
        .replace(/</g, "&lt;")
        .replace(/>/g, "&gt;")
        .replace(/"/g, "&quot;")
        .replace(/'/g, "&#039;");
}

// Load files when page loads
document.addEventListener('DOMContentLoaded', () => {
    setupUpload();
    setupSearch();
    setupRouter();
    setupStorageSwitch();

    // Handle initial route
    handleRoute();
});

// Fetch files from API and display them
async function loadFiles(path) {
    currentPath = path;

    try {
        const params = new URLSearchParams();
        if (path) params.set('path', path);
        if (activeStorage) params.set('storage', activeStorage);
        const query = params.toString();
        const url = query ? `/api/files/browse?${query}` : '/api/files/browse';
        const response = await fetch(url);

        if (!response.ok) {
            let errorMessage = `Failed to load files (${response.status})`;
            try {
                const error = await response.json();
                errorMessage = error.error || errorMessage;
            } catch (e) {
                errorMessage = response.statusText || errorMessage;
            }
            showError(errorMessage);
            return;
        }

        const data = await response.json();
        displayFiles(data.items);
        displayBreadcrumb(path);
        displayStats(data.stats);
        hideError();

    } catch (error) {
        showError('Error connecting to server: ' + error.message);
    }
}

// Display files in the list
function displayFiles(files) {
    const fileList = document.getElementById('file-list');

    if (!files || files.length === 0) {
        fileList.innerHTML = '<p class="empty">This folder is empty</p>';
        return;
    }

    // Build HTML for file list
    let html = '<ul>';

    files.forEach(file => {
        const icon = file.isDirectory ? '📁' : '📄';
        const className = file.isDirectory ? 'folder' : 'file';
        const sizeText = file.isDirectory ? '' : ` <span class="size">(${formatFileSize(file.size)})</span>`;

        html += `
            <li class="${className}" data-path="${escapeHtml(file.path)}" data-is-directory="${file.isDirectory}">
                <span class="icon">${icon}</span>
                <span class="name">${escapeHtml(file.name)}</span>
                ${sizeText}
            </li>
        `;
    });

    html += '</ul>';
    fileList.innerHTML = html;

    // Add click handlers
    fileList.querySelectorAll('li').forEach(item => {
        item.addEventListener('click', () => {
            const path = item.getAttribute('data-path');
            const isDirectory = item.getAttribute('data-is-directory') === 'true';

            if (isDirectory) {
                // Navigate into folder
                navigateTo(path);
            } else {
                // Download file
                downloadFile(path);
            }
        });
    });
}

// Display breadcrumb navigation
function displayBreadcrumb(path) {
    const breadcrumb = document.getElementById('breadcrumb');

    if (!path) {
        breadcrumb.innerHTML = '<span class="crumb active">Home</span>';
        return;
    }

    // Split path into parts
    const parts = path.split('/').filter(p => p);
    let html = '<span class="crumb" data-path="">Home</span>';

    let pathBuilder = '';
    parts.forEach((part, index) => {
        pathBuilder += (pathBuilder ? '/' : '') + part;
        const isLast = index === parts.length - 1;
        const className = isLast ? 'crumb active' : 'crumb';

        html += ` <span class="separator">/</span> `;
        html += `<span class="${className}" data-path="${escapeHtml(pathBuilder)}">${escapeHtml(part)}</span>`;
    });

    breadcrumb.innerHTML = html;

    // Add click handlers for breadcrumb navigation
    breadcrumb.querySelectorAll('.crumb:not(.active)').forEach(crumb => {
        crumb.addEventListener('click', () => {
            const path = crumb.getAttribute('data-path');
            navigateTo(path);
        });
    });
}

// Display stats panel
function displayStats(stats) {
    const statsDiv = document.getElementById('stats');

    if (!stats) {
        statsDiv.innerHTML = '';
        return;
    }

    statsDiv.innerHTML = `
        <span class="stat-item">📄 ${stats.totalFiles} file${stats.totalFiles !== 1 ? 's' : ''}</span>
        <span class="stat-separator">•</span>
        <span class="stat-item">📁 ${stats.totalFolders} folder${stats.totalFolders !== 1 ? 's' : ''}</span>
        <span class="stat-separator">•</span>
        <span class="stat-item">💾 ${formatFileSize(stats.totalSize)}</span>
    `;
}

// Format file size (bytes to KB/MB)
function formatFileSize(bytes) {
    if (bytes === 0) return '0 B';
    if (bytes < 1024) return bytes + ' B';
    if (bytes < 1024 * 1024) return (bytes / 1024).toFixed(1) + ' KB';
    return (bytes / (1024 * 1024)).toFixed(1) + ' MB';
}

// Show error message
function showError(message) {
    const errorDiv = document.getElementById('error');
    errorDiv.textContent = message;
    errorDiv.style.display = 'block';

    // Hide file list
    document.getElementById('file-list').style.display = 'none';
}

// Hide error message
function hideError() {
    document.getElementById('error').style.display = 'none';
    document.getElementById('file-list').style.display = 'block';
}

// Download a file
function downloadFile(path) {
    // Create download URL
    const params = new URLSearchParams({ path: path });
    if (activeStorage) params.set('storage', activeStorage);
    const url = `/api/files/download?${params.toString()}`;

    // Trigger download by creating a temporary link
    const downloadLink = document.createElement('a');
    downloadLink.href = url;
    downloadLink.download = '';  // Trigger download
    document.body.appendChild(downloadLink);
    downloadLink.click();
    document.body.removeChild(downloadLink);
}

// Setup upload functionality
function setupUpload() {
    const uploadButton = document.getElementById('upload-button');
    const fileInput = document.getElementById('file-input');

    uploadButton.addEventListener('click', () => {
        fileInput.click();
    });

    fileInput.addEventListener('change', async (e) => {
        const files = e.target.files;
        if (files.length === 0) return;

        // Validate file types
        const allowedExtensions = ['.txt', '.pdf', '.docx', '.xlsx', '.jpg', '.jpeg', '.png', '.gif', '.bmp'];
        const invalidFiles = [];

        for (let file of files) {
            const extension = '.' + file.name.split('.').pop().toLowerCase();
            if (!allowedExtensions.includes(extension)) {
                invalidFiles.push(file.name);
            }
        }

        if (invalidFiles.length > 0) {
            showToast(`Invalid file type(s): ${invalidFiles.join(', ')}. Allowed: ${allowedExtensions.join(', ')}`, 'error');
            fileInput.value = ''; // Reset input
            return;
        }

        await uploadFiles(files);
        fileInput.value = ''; // Reset input
    });
}

// Upload files to current directory
async function uploadFiles(files) {
    showToast(`Uploading ${files.length} file(s)...`, 'info');

    try {
        for (let i = 0; i < files.length; i++) {
            const file = files[i];

            const formData = new FormData();
            formData.append('file', file);
            if (currentPath) {
                formData.append('path', currentPath);
            }
            if (activeStorage) {
                formData.append('storage', activeStorage);
            }

            const response = await fetch('/api/files/upload', {
                method: 'POST',
                body: formData
            });

            if (!response.ok) {
                let errorMessage = `Upload failed (${response.status})`;
                try {
                    const error = await response.json();
                    errorMessage = error.error || errorMessage;
                } catch (e) {
                    // Response wasn't JSON, use status text
                    errorMessage = response.statusText || errorMessage;
                }
                throw new Error(errorMessage);
            }
        }

        // Success - reload files
        showToast(`✓ Uploaded ${files.length} file(s) successfully`, 'success');
        loadFiles(currentPath);

    } catch (error) {
        showToast(`✗ Upload failed: ${error.message}`, 'error');
    }
}

// Show toast notification
function showToast(message, type = 'info') {
    const toast = document.getElementById('toast');

    // Determine label based on type
    let label = 'Info';
    if (type === 'success') label = 'Success';
    if (type === 'error') label = 'Error';

    // Structure: label (colored) + message (black)
    toast.innerHTML = `
        <div class="toast-label">${label}</div>
        <div class="toast-message">${message}</div>
    `;

    toast.className = `toast ${type} show`;

    setTimeout(() => {
        toast.className = 'toast';
    }, type === 'error' ? 5000 : 3000);
}

// ---- Storage choice (internal or external) ----

// Values must match StorageSelector.SelectStorage() in StorageController's backend
const STORAGE_LABELS = {
    InternalStorage: 'Internal storage',
    ExternalStorage: 'External storage'
};

// Where the choice is remembered between page loads
const STORAGE_KEY = 'storageType';
const STORAGE_PATH_KEY = 'externalStoragePath';

// Storage the client is currently using; null until the client picks one
let activeStorage = null;

// Last external folder path accepted by the server
let activeExternalPath = '';

// True while a switch request is in flight
let storageSwitching = false;

// Accept the backend's names, plus the old 'internal' / 'external' values
function normalizeStorage(value) {
    if (!value) return null;
    const key = String(value).trim().toLowerCase();
    if (key === 'internalstorage' || key === 'internal') return 'InternalStorage';
    if (key === 'externalstorage' || key === 'external') return 'ExternalStorage';
    return null;
}

function getSelectedStorage() {
    const selected = document.querySelector('input[name="storage-type"]:checked');
    return selected ? selected.value : null;
}

function setSelectedStorage(storage) {
    document.querySelectorAll('input[name="storage-type"]').forEach(input => {
        input.checked = input.value === storage;
    });
}

function readSavedStorage() {
    try {
        return normalizeStorage(window.localStorage.getItem(STORAGE_KEY));
    } catch (e) {
        return null;
    }
}

function saveStorage(storage) {
    try {
        window.localStorage.setItem(STORAGE_KEY, storage);
    } catch (e) {
        // Private mode can block storage; the choice still applies to this page
    }
}

function readSavedExternalPath() {
    try {
        return window.localStorage.getItem(STORAGE_PATH_KEY) || '';
    } catch (e) {
        return '';
    }
}

function saveExternalPath(path) {
    activeExternalPath = path;
    try {
        window.localStorage.setItem(STORAGE_PATH_KEY, path);
    } catch (e) {
        // Private mode can block storage; the path still applies to this page
    }
}

// Reflect the active storage in the status line, the cards and the button
function renderStorageState() {
    const status = document.getElementById('storage-status');
    const button = document.getElementById('switch-storage-button');
    const pathRow = document.getElementById('external-path-row');
    const pathInput = document.getElementById('external-path-input');
    const selected = getSelectedStorage();
    const label = STORAGE_LABELS[activeStorage] || null;
    const needsPath = selected === 'ExternalStorage';
    const currentPath = needsPath && pathInput ? pathInput.value.trim() : '';
    const hasPath = !needsPath || currentPath !== '';
    // A user may intentionally confirm the already-active storage again.
    // Do not disable the button merely because the selected value matches
    // the value remembered in localStorage.

    document.querySelectorAll('.storage-option').forEach(option => {
        option.classList.toggle('is-active', option.dataset.storage === activeStorage);
    });

    if (pathRow) {
        pathRow.hidden = !needsPath;
    }

    if (status) {
        status.textContent = label ? `Using ${label}` : 'No storage chosen yet';
        status.className = 'storage-status' + (label ? ' active' : '');
    }

    if (button) {
        button.disabled = storageSwitching || !selected || !hasPath;
        button.textContent = storageSwitching ? 'Switching…' : 'Use this storage';
    }
}

// Setup the internal / external storage chooser against StorageController
function setupStorageSwitch() {
    const inputs = document.querySelectorAll('input[name="storage-type"]');
    const button = document.getElementById('switch-storage-button');
    const pathInput = document.getElementById('external-path-input');

    if (!inputs.length || !button) return;

    activeStorage = readSavedStorage();
    activeExternalPath = readSavedExternalPath();
    if (pathInput) {
        pathInput.value = activeExternalPath;
        pathInput.addEventListener('input', renderStorageState);
    }

    setSelectedStorage(activeStorage);
    renderStorageState();

    // Some TV browsers/remote controls do not reliably dispatch "change"
    // for radio inputs. Listen to click and keyboard activation as fallbacks.
    for (var i = 0; i < inputs.length; i++) {
        inputs[i].addEventListener('change', renderStorageState);
        inputs[i].addEventListener('click', renderStorageState);
        inputs[i].addEventListener('keyup', function (event) {
            var key = event.key || event.keyCode;
            if (key === 'Enter' || key === ' ' || key === 13 || key === 32 || key === 'ArrowLeft' || key === 'ArrowRight' || key === 37 || key === 39) {
                renderStorageState();
            }
        });
    }

    // Also listen on the option cards. This helps when the TV remote focuses
    // and activates the label/card instead of the radio input itself.
    var storageOptions = document.querySelectorAll('.storage-option');
    for (var j = 0; j < storageOptions.length; j++) {
        storageOptions[j].addEventListener('click', function () {
            // Allow the browser to update the radio's checked state first.
            window.setTimeout(renderStorageState, 0);
        });
    }

    button.addEventListener('click', () => {
        const selected = getSelectedStorage();
        if (selected && !storageSwitching) {
            chooseStorage(selected);
        }
    });
}

// Ask the server to switch storage, then show the result
async function chooseStorage(storage) {
    let externalPath = null;

    if (storage === 'ExternalStorage') {
        const pathInput = document.getElementById('external-path-input');
        externalPath = pathInput ? pathInput.value.trim() : '';
        if (!externalPath) {
            showError('Enter the external storage folder path');
            return;
        }
    }

    storageSwitching = true;
    hideError();
    renderStorageState();

    try {
        if (storage === 'ExternalStorage') {
            const saveResponse = await fetch('/api/storage/external', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ path: externalPath })
            });

            if (!saveResponse.ok) {
                let errorMessage = `Could not save external path (${saveResponse.status})`;
                try {
                    const error = await saveResponse.json();
                    errorMessage = error.error || error.detail || errorMessage;
                } catch (e) {
                    errorMessage = saveResponse.statusText || errorMessage;
                }
                throw new Error(errorMessage);
            }

            const saved = await saveResponse.json();
            const savedPath = saved.rootPath || externalPath;
            const pathInput = document.getElementById('external-path-input');
            if (pathInput) pathInput.value = savedPath;
            saveExternalPath(savedPath);
        }

        const response = await fetch(`/api/storage/choose?storage=${encodeURIComponent(storage)}`);

        if (!response.ok) {
            let errorMessage = `Could not switch storage (${response.status})`;
            try {
                const error = await response.json();
                errorMessage = error.error || error.detail || errorMessage;
            } catch (e) {
                errorMessage = response.statusText || errorMessage;
            }
            throw new Error(errorMessage);
        }

        // StorageController.ChooseStorage returns no body, so trust the requested
        // value unless the server ever starts answering with one
        let confirmed = storage;
        if (response.status !== 204) {
            try {
                const data = await response.json();
                confirmed = normalizeStorage(data.storage || data.requested || data.strategy) || storage;
            } catch (e) {
                // Empty or non-JSON body: the request still succeeded
            }
        }

        activeStorage = confirmed;
        saveStorage(confirmed);
        setSelectedStorage(confirmed);
        renderStorageState();
        showToast(`✓ Now using ${STORAGE_LABELS[confirmed]}`, 'success');

        // The two locations hold different files, so start again from home
        const alreadyHome = !window.location.hash || window.location.hash === '#/';
        navigateTo('');
        if (alreadyHome) {
            loadFiles('');
        }

    } catch (error) {
        renderStorageState();
        showError(`Could not switch storage: ${error.message}`);
    } finally {
        storageSwitching = false;
        renderStorageState();
    }
}

// Setup search functionality
function setupSearch() {
    const searchInput = document.getElementById('search-input');
    const searchButton = document.getElementById('search-button');
    const clearButton = document.getElementById('clear-search-button');

    // Search button click
    searchButton.addEventListener('click', () => {
        const query = searchInput.value.trim();
        if (query) {
            searchWithQuery(query);
        }
    });

    // Enter key in search input
    searchInput.addEventListener('keypress', (e) => {
        if (e.key === 'Enter') {
            const query = searchInput.value.trim();
            if (query) {
                searchWithQuery(query);
            }
        }
    });

    // Clear button click
    clearButton.addEventListener('click', () => {
        searchInput.value = '';
        clearButton.style.display = 'none';
        navigateTo(currentPath);
    });

    // Auto-clear when search input is emptied
    searchInput.addEventListener('input', () => {
        if (searchInput.value.trim() === '') {
            clearButton.style.display = 'none';
            navigateTo(currentPath);
        }
    });
}

// Perform search
async function performSearch(query) {
    try {
        const params = new URLSearchParams({ query: query, path: currentPath });
        if (activeStorage) params.set('storage', activeStorage);
        const url = `/api/files/search?${params.toString()}`;
        const response = await fetch(url);

        if (!response.ok) {
            let errorMessage = `Search failed (${response.status})`;
            try {
                const error = await response.json();
                errorMessage = error.error || errorMessage;
            } catch (e) {
                errorMessage = response.statusText || errorMessage;
            }
            showError(errorMessage);
            return;
        }

        const data = await response.json();
        displaySearchResults(data);
        hideError();

        // Show clear button
        document.getElementById('clear-search-button').style.display = 'block';

    } catch (error) {
        showError('Error connecting to server: ' + error.message);
    }
}

// Display search results
function displaySearchResults(data) {
    const fileList = document.getElementById('file-list');
    const breadcrumb = document.getElementById('breadcrumb');
    const statsDiv = document.getElementById('stats');

    // Update breadcrumb to show search mode
    breadcrumb.innerHTML = `<span class="crumb active">Search results for "${escapeHtml(data.query)}"</span>`;

    // Update stats to show result count
    statsDiv.innerHTML = `<span class="stat-item">🔍 ${data.totalResults} result${data.totalResults !== 1 ? 's' : ''} found</span>`;

    // Display results
    if (!data.results || data.results.length === 0) {
        fileList.innerHTML = '<p class="empty">No results found</p>';
        return;
    }

    // Build HTML for search results (similar to displayFiles but with file path)
    let html = '<ul>';

    data.results.forEach(file => {
        const icon = file.isDirectory ? '📁' : '📄';
        const className = file.isDirectory ? 'folder' : 'file';
        const sizeText = file.isDirectory ? '' : ` <span class="size">(${formatFileSize(file.size)})</span>`;

        html += `
            <li class="${className}" data-path="${escapeHtml(file.path)}" data-is-directory="${file.isDirectory}">
                <span class="icon">${icon}</span>
                <span class="name">${escapeHtml(file.name)}</span>
                ${sizeText}
                <span class="file-path">${escapeHtml(file.path)}</span>
            </li>
        `;
    });

    html += '</ul>';
    fileList.innerHTML = html;

    // Add click handlers
    fileList.querySelectorAll('li').forEach(item => {
        item.addEventListener('click', () => {
            const path = item.getAttribute('data-path');
            const isDirectory = item.getAttribute('data-is-directory') === 'true';

            if (isDirectory) {
                // Navigate into folder
                navigateTo(path);
                // Hide clear button when navigating away from search
                document.getElementById('clear-search-button').style.display = 'none';
                document.getElementById('search-input').value = '';
            } else {
                // Download file
                downloadFile(path);
            }
        });
    });
}

// Setup routing (deep-linking support)
function setupRouter() {
    // Listen for browser back/forward button
    window.addEventListener('hashchange', handleRoute);
}

// Handle route changes
function handleRoute() {
    const hash = window.location.hash.slice(1); // Remove #

    if (!hash || hash === '/') {
        // Root - browse home directory
        loadFiles('');
        return;
    }

    // Parse hash for route and parameters
    const [route, queryString] = hash.split('?');
    const params = new URLSearchParams(queryString);

    if (route === '/browse') {
        const path = params.get('path') || '';
        loadFiles(path);
    } else if (route === '/search') {
        const query = params.get('query') || '';
        if (query) {
            document.getElementById('search-input').value = query;
            performSearch(query);
        }
    }
}

// Navigate to a path (updates URL)
function navigateTo(path) {
    if (path) {
        window.location.hash = `#/browse?path=${encodeURIComponent(path)}`;
    } else {
        window.location.hash = '#/';
    }
}

// Search with query (updates URL)
function searchWithQuery(query) {
    window.location.hash = `#/search?query=${encodeURIComponent(query)}`;
}