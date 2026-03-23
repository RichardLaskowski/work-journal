(() => {
    const databaseName = "worklog";
    const storeName = "documents";
    let dbPromise;

    function openDb() {
        if (dbPromise) {
            return dbPromise;
        }

        dbPromise = new Promise((resolve, reject) => {
            const request = window.indexedDB.open(databaseName, 1);

            request.onupgradeneeded = () => {
                const database = request.result;

                if (!database.objectStoreNames.contains(storeName)) {
                    database.createObjectStore(storeName);
                }
            };

            request.onsuccess = () => resolve(request.result);
            request.onerror = () => reject(request.error);
        });

        return dbPromise;
    }

    async function withStore(mode, callback) {
        const database = await openDb();

        return await new Promise((resolve, reject) => {
            const transaction = database.transaction(storeName, mode);
            const store = transaction.objectStore(storeName);
            const request = callback(store);

            request.onsuccess = () => resolve(request.result ?? null);
            request.onerror = () => reject(request.error);
        });
    }

    window.WorkLogIndexedDb = {
        initialize: async () => {
            await openDb();
        },
        get: async (key) => {
            return await withStore("readonly", (store) => store.get(key));
        },
        listKeys: async (prefix) => {
            const keys = await withStore("readonly", (store) => store.getAllKeys());
            return (keys ?? []).filter((key) => typeof key === "string" && key.startsWith(prefix));
        },
        set: async (key, value) => {
            await withStore("readwrite", (store) => store.put(value, key));
        }
    };
})();