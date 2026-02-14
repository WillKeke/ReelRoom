window.watchParty = {
    copyToClipboard: async (text) => {
        try {
            await navigator.clipboard.writeText(text);
            return true;
        }
        catch {
            return false;
        }
    },
    getLocalStorageItem: (key) => window.localStorage.getItem(key),
    setLocalStorageItem: (key, value) => window.localStorage.setItem(key, value),
};
