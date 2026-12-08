// Small helpers called from C# through IJSRuntime.
window.foreLess = {
  // Saves text (the scorecard CSV) as a file download.
  downloadText: function (fileName, text, mimeType) {
    const blob = new Blob([text], { type: (mimeType || "text/plain") + ";charset=utf-8" });
    const url = URL.createObjectURL(blob);
    const link = document.createElement("a");
    link.href = url;
    link.download = fileName;
    document.body.appendChild(link);
    link.click();
    link.remove();
    setTimeout(function () { URL.revokeObjectURL(url); }, 1000);
  }
};

// Close button on the error bar.
document.addEventListener("click", function (event) {
  if (event.target instanceof Element && event.target.matches("#blazor-error-ui .dismiss")) {
    document.getElementById("blazor-error-ui").style.display = "none";
  }
});
