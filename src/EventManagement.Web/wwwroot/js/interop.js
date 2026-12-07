window.eventApp = {
    // Minutes between UTC and the browser's local time (UTC - local), used to show/enter local times.
    tzOffsetMinutes: () => new Date().getTimezoneOffset(),

    downloadFile: (fileName, contentType, text) => {
        const blob = new Blob([text], { type: contentType });
        const url = URL.createObjectURL(blob);
        const a = document.createElement("a");
        a.href = url;
        a.download = fileName;
        document.body.appendChild(a);
        a.click();
        document.body.removeChild(a);
        URL.revokeObjectURL(url);
    }
};
